#!/bin/bash
# 0.7.0: merge, demon, armours, menu, scene, trials, the real build with zip. Output: Temp/build07_run.log
cd "$(dirname "$0")/../../.."; exec > Temp/build07_run.log 2>&1
D=Drafts/Round11; stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
E(){ for try in 1 2; do said=$(unity command --project-path . script eval --timeout 900 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)"); echo "$(date +%T) $said" | cut -c1-300 | tail -4; echo "$said" | grep -q "Failed to execute command" || break; sleep 20; done; ! echo "$said" | grep -qiE "exception|failed to execute|status: (failed|error)|error CS"; }
cp $D/parts2.txt $D/parts.txt; date +%T; node $D/merge.js $(cat $D/parts.txt) | tail -3; [ "${PIPESTATUS[0]}" = 0 ] || stop merge
[ -d $D/hiding2/AgentScripts ] && cp $D/hiding2/AgentScripts/* AgentScripts/
bash AgentScripts/go.sh | tee Temp/go.txt | cut -c1-900; grep -q "failed: false" Temp/go.txt && grep -qE "status: (completed|up_to_date)" Temp/go.txt || stop compile
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); Shared.ArmourSword(); Shared.ArmourHalberd(); Shared.ArmourAxe(); Shared.FireBasket(); return Demon.Build().name;' || stop models
E 'UnityEditor.AssetDatabase.SaveAssets(); return MenuScene.Build();' || stop menu
bash AgentScripts/night.sh scene; tail -1 Temp/night.log | grep -q "NIGHT DONE" || { tail -5 Temp/night.log; stop scene; }
bash AgentScripts/night-tools.sh > Temp/tools.txt 2>&1; grep -E "^(WRONG|NIGHT)|message" Temp/tools.txt | cut -c1-230
bash AgentScripts/night-loop.sh hunter | tail -4 | cut -c1-200
unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Problem --timeout 300 </dev/null 2>&1 | cut -c1-500 | head -3
tasklist | grep -q "^All In.exe" && stop "ALL IN IS OPEN"
unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Make --timeout 1800 </dev/null 2>&1 | cut -c1-600 | head -4
bash AgentScripts/exe.sh players
cp $D/join/HELP.txt "Build/All In/HELP.txt"
(cd Build && rm -f "All In.zip" && /c/Windows/System32/tar.exe -a -c -f "All In.zip" --exclude "*DontShip*" "All In"; ls -la "All In.zip")
echo "$(date +%T) RUN DONE"
