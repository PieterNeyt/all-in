#!/bin/bash
# Eats in the scene Night: once caught halfway, once to the end with a second one after it, once the giant one. Needs the open editor. Pictures: Temp/Shots/game_shroom_*.png.
cd "$(dirname "$0")/.."
for what in caught whole rainbow; do bash AgentScripts/trial.sh Night TryShroom TryShroom.Run "[\"$what\",75]" 100 >/dev/null 2>&1; cat Temp/Shots/game_shroom.txt; done
