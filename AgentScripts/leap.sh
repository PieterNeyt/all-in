#!/bin/bash
# The film of the front door as one sheet: leap.sh name players dead every from until columns width -> Temp/Shots/sheet <name>.png
cd "$(dirname "$0")/.."; rm -f Temp/Shots/$1_[0-9]*.png
bash AgentScripts/trial.sh Night TryFinale TryFinale.${KIND:-Leap} "[\"$1\", $2, $3, $4, $5, $6]" 230
bash AgentScripts/sheet.sh $1 $7 $8
