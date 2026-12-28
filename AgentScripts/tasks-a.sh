#!/bin/bash
# Does tasks 1 to 12 in the scene Night. Needs the open editor. tasks-a.sh [chain,beam2,...], see TryTasksA.cs; without anything all of them, in three nights. Output: Temp/Shots/tasks_a.txt and tasks_a_*.png.
cd "$(dirname "$0")/.." || exit 1
log=Temp/Shots/tasks_a.txt; mkdir -p Temp/Shots; all=0
for some in ${1:-chain,beam,beam2,sort,search,search2,drain pipe,pipe2,hold2,shy,table,table2 wheels,midnight,midnight2,hang2,portraits,paint,pose2,cases}; do
  rm -f "$log"
  said=$(bash AgentScripts/trial.sh Night TryTasksA TryTasksA.Run "[\"$some\",900]" 930 2>&1)
  if [ -s "$log" ]; then cat "$log"; else echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
  echo "$said" | grep -E '"(message|stackTrace)":' | head -6
  tail -1 "$log" | grep -q "^CHORES OK" || all=1
done
exit $all
