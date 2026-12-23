#!/bin/bash
# Pictures of the open hall from eye level: Temp/Shots/hall.png.
cd "$(dirname "$0")/.."
mkdir -p Temp/Shots
L(){ unity command --project-path . script run --timeout 100 --file AgentScripts/Interior.cs --entry Interior.Look --args "$1" < /dev/null | grep -i error; }
L '["hall1",0,1.4,1.1,0,2.6,14,68]'
L '["hall2",0,7,24,0,2,4,75]'
L '["hall3",4,1.4,10,-12,1.6,9,70]'
L '["hall4",-5,1.4,9,12,1.6,8,70]'
L '["hall5",4.4,1.4,23.2,-0.8,1.1,26.2,75]'
L '["hall6",0,1.4,8,0,8.6,27,45]'
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
cd Temp/Shots; "$F" -y -loglevel error -i hall1.png -i hall2.png -i hall3.png -i hall4.png -i hall5.png -i hall6.png -filter_complex "[0]scale=960:-1[a];[1]scale=960:-1[b];[2]scale=960:-1[c];[3]scale=960:-1[d];[4]scale=960:-1[e];[5]scale=960:-1[f];[a][b]hstack[x];[c][d]hstack[y];[e][f]hstack[z];[x][y][z]vstack=3" hall.png
