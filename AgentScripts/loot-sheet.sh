#!/bin/bash
# Finds the places of the faces (loot-sheet.sh spots), or takes pictures of all living loot (loot-sheet.sh) in Temp/Shots/loot_*.png. Opens an empty scene.
cd "$(dirname "$0")/.."; R="unity command --project-path . script run --timeout 300"
Q(){ grep -iE "return|result|error|exception|laid|faces" | cut -c1-300; }
if [ "$1" = spots ]; then $R --file AgentScripts/TryLoot.cs --entry TryLoot.Spots </dev/null | Q; exit; fi
P(){ $R --file AgentScripts/TryLoot.cs --entry TryLoot.Sheet --args "[$2,$3]" </dev/null | Q; $R --file AgentScripts/Shot.cs --entry Shot.Take --args "[\"loot_$1\",2.8,-1.68,-8.5,2.8,-1.68,0,30]" </dev/null | grep -iE "error|exception"; }
P asleep -1 false; P awake 0 false; P open 1 false; P back 0 true
