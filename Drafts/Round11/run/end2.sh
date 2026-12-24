#!/bin/bash
# 0.8.2: PARTS="..." end2.sh puts READY parts onto Assets, makes what is new, plays the trials and builds the test exe. Log: Temp/end2_run.log
cd "$(dirname "$0")/../../.."; exec > Temp/end2_run.log 2>&1; D=Drafts/Round11; stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
E(){ for try in 1 2; do said=$(unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)"); echo "$(date +%T) $said" | cut -c1-300 | tail -3; echo "$said" | grep -q "Failed to execute command" || break; sleep 20; done; ! echo "$said" | grep -qiE "exception|failed to execute|status: (failed|error)|error CS"; }
date +%T; rm -rf Temp/before_end2; mkdir -p Temp/before_end2; cp -r Assets/Scripts Assets/Editor Assets/Resources Temp/before_end2/
for p in $PARTS; do
  [ -f $D/$p/READY ] || { echo "$p: not ready, left out"; continue; }; [ -f $D/$p/IN ] && { echo "$p: is in already"; continue; }
  [ -d $D/$p/Assets ] && cp -r $D/$p/Assets/. Assets/
  [ -f $D/$p/FIXES.md ] && { said=$(node AgentScripts/fixes.js $D/$p/FIXES.md really 2>&1); echo "$p: $(echo "$said" | tail -1)"; echo "$said" | grep -q WRITTEN && ! echo "$said" | grep -q "not written" || stop "$p does not fit"; }
  [ -d $D/$p/AgentScripts ] && cp -r $D/$p/AgentScripts/. AgentScripts/; touch $D/$p/IN
done
touch Temp/end2_start; bash AgentScripts/go.sh > Temp/go.txt; cut -c1-900 Temp/go.txt; grep -q "failed: false" Temp/go.txt || stop compile
[ Library/ScriptAssemblies/Assembly-CSharp.dll -nt Temp/end2_start ] || stop "Unity did not compile"
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
[ -f $D/sound2/IN ] && [ ! -f $D/sound2/MADE ] && touch $D/sound2/MADE && { E 'return ShopSound.Make("Seal hums");' || stop sound; }
[ -f $D/worm/IN ] && { E 'return GeraldSetup.Models();' || stop planks; }
E 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";'
[ -f $D/cost/IN ] && [ ! -f $D/cost/MADE ] && { E "return await HallScene.Build();" || stop hall; touch $D/cost/MADE; }
E "return MenuScene.Build();" || stop menu
E 'return NightSetup.Build();' || stop night
E 'return MixerSetup.Refresh();' || stop mixer
bash AgentScripts/trial.sh Night TryTurn TryTurn.Run "[]" 90
rm -f Temp/Shots/stare_*; bash AgentScripts/trial.sh Night TryStare TryStare.Run "[]" 90
[ -n "$SHORT" ] && { echo "$(date +%T) TRIALS DONE"; exit; }
bash AgentScripts/night-tools.sh > Temp/tools.txt 2>&1; grep -E "^(WRONG|NIGHT)|message" Temp/tools.txt | cut -c1-260
bash AgentScripts/exe.sh build release | cut -c1-300 | tail -2
echo "$(date +%T) TRIALS DONE"
