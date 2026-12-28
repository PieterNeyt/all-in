#!/bin/bash
# goods.sh: makes the ingredients again and takes one sheet of them, Temp/Shots/sheet.png
cd "$(dirname "$0")/.."
bash AgentScripts/ev.sh 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); int n = Ingredients.All().Length; UnityEditor.AssetDatabase.SaveAssets(); return n;'
unity command --project-path . script run --file AgentScripts/SeeIngredients.cs --entry SeeIngredients.Run --timeout 120 </dev/null 2>&1 | cut -c1-600 | head -4
cd Temp/Shots; ffmpeg -y -loglevel error -i good_Salt.png -i good_ToadSweat.png -i good_ColdMoon.png -i good_WidowsBlush.png -i good_Nightshade.png -i good_Thistle.png -i good_Knuckles.png -i good_Tail.png -filter_complex "[0][1][2][3]hstack=4[a];[4][5][6][7]hstack=4[b];[a][b]vstack,scale=2000:-1" sheet.png
