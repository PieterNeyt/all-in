#!/bin/bash
# The end at the front door with him somewhere else every time: ending.sh [rooms], by number as in NightRing. Tells in Temp/Shots/ending_<room>.txt, pictures beside it.
cd "$(dirname "$0")/.." || exit 1
for room in ${*:-10 12}; do find Temp/Shots -maxdepth 1 -name "ending_${room}_*.png" -delete; bash AgentScripts/trial.sh Night TryEnding TryEnding.Run "[$room, 110]" 130; done
