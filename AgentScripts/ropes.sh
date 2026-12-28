#!/bin/bash
# Caught, behind a minion to a hook and loose again, in the scene Night, in Play Mode. Needs the open editor. Pictures Temp/Shots/ropes_*.png
#   ropes.sh           three of them, and a friend who gets one down
#   ropes.sh ride      alone, from the farthest room: a horn, and the whole way to a hook
#   ropes.sh over      everybody caught, and the night goes on
#   ropes.sh loose     alone, off a hook and off a cross with the keys
cd "$(dirname "$0")/.." || exit 1
entry=Hooks; [ "$1" = ride ] && entry=Ropes; [ "$1" = over ] && entry=Over; [ "$1" = loose ] && entry=Loose
log=Temp/Shots/ropes.txt; mkdir -p Temp/Shots; rm -f "$log"
said=$(bash AgentScripts/trial.sh Night TryRopes "TryRopes.$entry" "[300]" 340 2>&1)
if [ -s "$log" ]; then cat "$log"; else echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
echo "$said" | grep -E '"(message|stackTrace)":' | head -6
