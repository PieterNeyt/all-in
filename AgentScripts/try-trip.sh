#!/bin/bash
# Plays the trip in the scene Trip: try-trip.sh [from] [to] [acts, added up: 1 fingers, 2 melt, 4 throat, 8 balloons, 16 paper, 32 all faces, 64 fold, 128 tiny, 512 zipper]. Pictures and numbers: Temp/Shots/game_trip*. Everything: about 80 s.
cd "$(dirname "$0")/.."; rm -f Temp/Shots/game_trip*
bash AgentScripts/trial.sh Trip TryTrip TryTrip.Run "[${1:-0},${2:-105},${3:-7}]" 160
