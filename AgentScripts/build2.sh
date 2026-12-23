#!/bin/bash
# Doors once more, then the exe that plays itself with two, and beside it the build of the players. Output: Temp/build2.log
cd "$(dirname "$0")/.."; exec > Temp/build2.log 2>&1
echo "$(date +%T) doors"; bash AgentScripts/trial.sh Castle TryCastle TryCastle.Doors "[8]" 120
echo "$(date +%T) tour build"; bash AgentScripts/exe.sh build release
echo "$(date +%T) two"; STAY=8 bash AgentScripts/exe.sh two Dinner > Temp/two.log 2>&1 &
sleep 2; echo "$(date +%T) players"; bash AgentScripts/hotfix.sh
wait; cat Temp/hotfix.log Temp/two.log; echo "$(date +%T) BUILD2 DONE"
