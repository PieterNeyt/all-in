#!/bin/bash
# Everything from the parts to a test exe; stops at the first fault. Output in Temp/friends_run.log
cd "$(dirname "$0")/../../.."; exec > Temp/friends_run.log 2>&1
stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
E(){ said=$(unity command --project-path . script eval --timeout 900 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)"); echo "$(date +%T) $said" | cut -c1-300 | tail -4; ! echo "$said" | grep -qiE "exception|status: (failed|error)|error CS"; }
cat Drafts/Round11/parts.txt; date +%T
node Drafts/Round11/merge.js $(cat Drafts/Round11/parts.txt) || stop merge
cp Drafts/Round11/tests/AgentScripts/*.cs Drafts/Round11/duo/AgentScripts/night-exe.sh AgentScripts/
bash AgentScripts/go.sh | tee Temp/go.txt | cut -c1-900; grep -q "failed: false" Temp/go.txt || stop compile
for step in "$@"; do E "$step" || stop "$step"; done
E 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";' || stop save
E 'return MenuScene.Build();' || stop menu
bash AgentScripts/night.sh scene; tail -2 Temp/night.log | cut -c1-300; tail -1 Temp/night.log | grep -q "NIGHT DONE" || stop scene
unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Problem --timeout 300 </dev/null 2>&1 | cut -c1-500 | head -6
bash AgentScripts/night-loop.sh | tail -5; bash AgentScripts/night-loop.sh hunter | tail -4
unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Make --timeout 1800 </dev/null 2>&1 | cut -c1-600 | head -8
echo "$(date +%T) RUN DONE"
