#!/bin/bash
# The films of the last night and the mirror door on sheets in ../show, a row for each shot: scenes.sh [films] [mild] [door], all three without a word.
cd "$(dirname "$0")/.."; S=../show; mkdir -p Temp/Shots $S; F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
sheet() { bash AgentScripts/sheet.sh $1 $2 $3; "$F" -y -loglevel error -i "Temp/Shots/sheet $1.png" "$S/$4.png"; }
for what in ${@:-films mild door}; do
  case $what in
    films) rm -f Temp/Shots/scenes_*; bash AgentScripts/trial.sh Night TryScenes TryScenes.Films "[false]" 150; sheet scenes_a 3 640 mirror-uit-de-muur; sheet scenes_b 3 640 mirror-in-de-hal;;
    mild) rm -f Temp/Shots/mild_*; bash AgentScripts/trial.sh Night TryScenes TryScenes.Films "[true]" 150; sheet mild_a 3 480 mirror-uit-de-muur-mild; sheet mild_b 3 480 mirror-in-de-hal-mild;;
    door) rm -f Temp/Shots/mirror_*; bash AgentScripts/trial.sh Night TryScenes TryScenes.Door "[]" 150; sheet mirror_ 3 640 mirror-spiegeldeur;;
  esac
done
