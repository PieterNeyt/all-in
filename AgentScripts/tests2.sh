#!/bin/bash
cd "$(dirname "$0")/.."; exec > Temp/tests2.log 2>&1
T(){ echo "$(date +%T) ##### $*"; bash AgentScripts/trial.sh "$@"; }
T Hall SeeStory SeeStory.Run "[4,420]" 300
T Castle TryCastle TryCastle.Fast "[]" 300
T Castle TryRooms TryRooms.Fast "[]" 300
echo "$(date +%T) TESTS2 DONE"
