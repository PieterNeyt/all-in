#!/bin/bash
# The end version: every part with READY goes straight onto Assets (fixes.js: a part goes in whole or not at all), make, trials. Log: Temp/final_run.log
cd "$(dirname "$0")/../../.."; exec > Temp/final_run.log 2>&1; D=Drafts/Round11; stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
E(){ for try in 1 2; do said=$(unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)"); echo "$(date +%T) $said" | cut -c1-300 | tail -3; echo "$said" | grep -q "Failed to execute command" || break; sleep 20; done; ! echo "$said" | grep -qiE "exception|failed to execute|status: (failed|error)|error CS"; }
date +%T; rm -rf Temp/before_final; mkdir -p Temp/before_final; cp -r Assets/Scripts Assets/Editor Temp/before_final/
for p in ${PARTS:-repair1 untie polish repair2 doors basket lamps}; do
  [ -f $D/$p/READY ] || { echo "$p: not ready, left out"; continue; }; [ -f $D/$p/IN ] && { echo "$p: is in already"; continue; }
  [ -f $D/$p/FIXES.md ] && { said=$(node AgentScripts/fixes.js $D/$p/FIXES.md really 2>&1); echo "$p: $(echo "$said" | tail -1)"; echo "$said" | grep -q WRITTEN || stop "$p does not fit"; }
  [ -d $D/$p/Assets ] && cp -r $D/$p/Assets/. Assets/; [ -d $D/$p/AgentScripts ] && cp -r $D/$p/AgentScripts/. AgentScripts/; touch $D/$p/IN
done
bash AgentScripts/go.sh > Temp/go.txt; cut -c1-900 Temp/go.txt; grep -q "failed: false" Temp/go.txt && grep -qE "status: (completed|up_to_date)" Temp/go.txt || stop compile
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); Bedroom.NightThings(); return "ropes";' || stop ropes
E 'return GeraldSetup.Models();' || stop gerald
E 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";' || stop save
[ -f $D/lamps/IN ] && { E 'return await HallScene.Build();' || stop hall; }
E 'return NightSetup.Build();' || stop night
E 'return MixerSetup.Refresh();' || stop mixer
bash AgentScripts/night-tools.sh > Temp/tools.txt 2>&1; grep -E "^(WRONG|NIGHT)|message" Temp/tools.txt | cut -c1-260
bash AgentScripts/night-loop.sh hunter 2>&1 | tail -4 | cut -c1-200
bash AgentScripts/exe.sh build release | cut -c1-300 | tail -2
echo "$(date +%T) TRIALS DONE"
