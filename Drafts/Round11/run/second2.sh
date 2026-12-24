#!/bin/bash
# After second.sh: the armours, the clash fixes, scene, trial of tools, test exe with two and four. Output: Temp/second2_run.log
cd "$(dirname "$0")/../../.."; exec > Temp/second2_run.log 2>&1
D=Drafts/Round11; stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
E(){ said=$(unity command --project-path . script eval --timeout 900 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)"); echo "$(date +%T) $said" | cut -c1-300 | tail -4; ! echo "$said" | grep -qiE "exception|status: (failed|error)|error CS"; }
cp $D/parts2.txt $D/parts.txt; date +%T; node $D/merge.js $(cat $D/parts.txt) | tail -3; [ "${PIPESTATUS[0]}" = 0 ] || stop merge
bash AgentScripts/go.sh | tee Temp/go.txt | cut -c1-900; grep -q "failed: false" Temp/go.txt || stop compile
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); Shared.ArmourSword(); Shared.ArmourHalberd(); Shared.ArmourAxe(); Shared.FireBasket(); UnityEditor.AssetDatabase.SaveAssets(); return "armours";' || stop armours
E 'return MenuScene.Build();' || stop menu
bash AgentScripts/night.sh scene; tail -1 Temp/night.log | grep -q "NIGHT DONE" || { tail -5 Temp/night.log; stop scene; }
bash AgentScripts/night-tools.sh > Temp/tools.txt 2>&1; tail -45 Temp/tools.txt | cut -c1-220
unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Problem --timeout 300 </dev/null 2>&1 | cut -c1-500 | head -3
bash AgentScripts/exe.sh build release | cut -c1-400 | tail -4
bash AgentScripts/night-exe.sh | tail -30 | cut -c1-220
bash AgentScripts/night-four.sh 4 | tail -45 | cut -c1-220
echo "$(date +%T) RUN DONE"
