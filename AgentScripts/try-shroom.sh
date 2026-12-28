#!/bin/bash
# Eats in the scene Night: once with the demon beside him, once to the end with a second one after it, once into the last day. Needs the open editor. Pictures: Temp/Shots/game_shroom_*.png.
cd "$(dirname "$0")/.."
for what in safe whole last; do bash AgentScripts/trial.sh Night TryShroom TryShroom.Run "[\"$what\",75]" 100 >/dev/null 2>&1; cat Temp/Shots/game_shroom.txt; done
