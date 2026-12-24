#!/bin/bash
# Makes everything again that the parts of round 10 changed. Output: Temp/round10.log
cd "$(dirname "$0")/.."; exec > Temp/round10.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -6; }
R(){ echo "$(date +%T) > $1.$2"; unity command --project-path . script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -8; }
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity"); return "opened";'
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
R Make Friends
R Make Rest
E 'return ScareModels.Make();'
R Interior FurnitureGame
R Interior Shell
E 'return RoomMaker.Make("Dining hall", true);'
E 'return await HallScene.Build();'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
E 'return MenuScene.Build();'
echo "$(date +%T) ROUND10 DONE"
