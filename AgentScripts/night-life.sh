#!/bin/bash
# Measures in the scene Night what lives there, in Play Mode. Needs the open editor.
#   night-life.sh rats      do they run through each other, and is there a warning at another door
#   night-life.sh leaves    how far his head is in a cupboard or a door, at 23:30 and after midnight
#   night-life.sh doors     only the doors
#   night-life.sh leaf2     the same for two cupboards, frame by frame
#   night-life.sh midnight  the film, the scream and the demon in one go; pictures Temp/Shots/midnight_*.png
#   night-life.sh later     the same in a game that has seen the film: only the scream
#   night-life.sh sight     how much a player really sees of him, for eight minutes
cd "$(dirname "$0")/.." || exit 1
case "$1" in
rats) entry=Rats ;; leaves) entry=Leaves ;; leaf2) entry=Leaf2 ;; doors) entry=Doorways ;; midnight) entry=Midnight ;; later) entry=LaterMidnight ;; sight) entry=Sight ;;
*) sed -n 2,9p "$0"; exit 1 ;;
esac
log=Temp/Shots/night_life.txt; mkdir -p Temp/Shots; rm -f "$log"
said=$(bash AgentScripts/trial.sh Night TryNightLife "TryNightLife.$entry" "[540]" 580 2>&1)
if [ -s "$log" ]; then cat "$log"; else echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
echo "$said" | grep -E '"(message|stackTrace)":' | head -6
