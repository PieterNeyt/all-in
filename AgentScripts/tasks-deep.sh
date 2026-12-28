#!/bin/bash
# Does tasks 25 to 30 in the scene Night: the kitchen, the torture room and the cellar. Needs the open editor. tasks-deep.sh [season,keys,...], see TryTasksDeep.cs. The pictures come in HotelAgents/show too.
cd "$(dirname "$0")/.." || exit 1
rm -f Temp/Shots/tasksb_*.png
bash AgentScripts/trial.sh Night TryTasksB TryTasksB.Run "[\"${1:-rooms,season,meat,meat2,keys,rack,rack2,barrel,bail,bail2}\",560]" 580
show=/c/Users/neytp/UnityProjects/HotelAgents/show; mkdir -p "$show"
for f in Temp/Shots/tasksb_*.png; do cp "$f" "$show/oldrooms-game-$(basename "$f" | sed 's/^tasksb_//')"; done
