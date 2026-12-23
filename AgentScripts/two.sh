#!/bin/bash
# The test exe with two, but never beside a game of the players: it needs the same port. Output: Temp/two.log
cd "$(dirname "$0")/.."; exec > Temp/two.log 2>&1
bash AgentScripts/exe.sh build release
if tasklist | grep -qi "^all in\.exe"; then echo "THE PLAYERS PLAY, not tested"; exit; fi
echo "$(date +%T) two"; STAY=8 bash AgentScripts/exe.sh two Dinner; echo "$(date +%T) TWO DONE"
