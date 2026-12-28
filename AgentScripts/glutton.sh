#!/bin/bash
# Makes the Glutton again in the open Overview and takes a picture of him in Temp/Shots.
cd "$(dirname "$0")/.."
bash AgentScripts/go.sh
R="unity command --project-path . script run"
$R --file AgentScripts/ShowGlutton.cs --entry ShowGlutton.Go --timeout 500 2>&1 | grep -E "result|error|xception" | cut -c1-500
$R --file AgentScripts/ShowGlutton.cs --entry ShowGlutton.Film --args '[108]' --timeout 300 2>&1 | grep -iE "result|error|exception" | cut -c1-300
ffmpeg -v error -y -framerate 12 -i Temp/Shots/glutton/%03d.png -vf "scale=480:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96[p];[b][p]paletteuse=dither=bayer:bayer_scale=4" Temp/Shots/glutton.gif
ls -la Temp/Shots/glutton.gif
ffmpeg -v error -y -i Temp/Shots/glutton/000.png -i Temp/Shots/glutton/027.png -i Temp/Shots/glutton/062.png -filter_complex hstack=inputs=3,scale=1800:-1 Temp/Shots/glutton-sheet.png
