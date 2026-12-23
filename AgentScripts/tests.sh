#!/bin/bash
# Plays up to the end of dinner in the Editor, one after the other. Output: Temp/tests.log
cd "$(dirname "$0")/.."; exec > Temp/tests.log 2>&1
T(){ echo "$(date +%T) ##### $*"; bash AgentScripts/trial.sh "$@"; }
T Castle TryCastle TryCastle.Rooms "" 300
T Castle TryRooms TryRooms.Run "" 300
T Castle TryCastle TryCastle.Doors "[8]" 200
T Castle TryLate TryLate.Run '["open",3]' 150
T Castle TryLate TryLate.Run '["table",3]' 150
T Dinner TryDinner TryDinner.Run "" 400
T Hall SeeStory SeeStory.Run '[2,420]' 400
echo "$(date +%T) TESTS DONE"
