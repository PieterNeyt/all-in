#!/bin/bash
# Makes the door of the last night again in the open Overview, with a gif in Temp/Shots/mirrordoor.gif.
cd "$(dirname "$0")/.."
bash AgentScripts/go.sh
R="unity command --project-path . script run"
$R --file AgentScripts/ShowMirrorDoor.cs --entry ShowMirrorDoor.Go --timeout 500 2>&1 | grep -E "result|error|xception" | cut -c1-500
$R --file AgentScripts/ShowMirrorDoor.cs --entry ShowMirrorDoor.Film --args '[132]' --timeout 300 2>&1 | grep -iE "result|error|exception" | cut -c1-300
cd Temp/Shots
ffmpeg -v error -y -framerate 12 -i mirrordoor/%03d.png -vf "scale=480:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96[p];[b][p]paletteuse=dither=bayer:bayer_scale=4" mirrordoor.gif
ffmpeg -v error -y -i mirrordoor/030.png -i mirrordoor/060.png -i mirrordoor/090.png -i mirrordoor/120.png -filter_complex "[0][1]hstack[a];[2][3]hstack[b];[a][b]vstack" mirrordoor-sheet.png
