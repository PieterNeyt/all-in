#!/bin/bash
# The models of the people, the scenes again, and test rounds. Output: Temp/round10.log
cd "$(dirname "$0")/.."; exec > Temp/round10.log 2>&1
bash AgentScripts/go.sh; sleep 15; until unity command --project-path . script recompile_status </dev/null | grep -qE "status: (completed|up_to_date|failed)"; do sleep 3; done
unity command --project-path . script recompile_status </dev/null | grep -q "failed: true" && echo "STOPPED does not compile" && exit 1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -6; }
R(){ echo "$(date +%T) > $1.$2"; unity command --project-path . script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" ${3:+--args "$3"} </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -8; }
T(){ echo "$(date +%T) ##### $*"; bash AgentScripts/trial.sh "$@"; }
R PictureLevels Make '[false]'
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
R Make Friends
R Make Rest
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
T Castle TryCastle TryCastle.Fast "[]" 300
T Dinner TryDinner TryDinner.Run "[]" 400
echo "$(date +%T) ROUND10B DONE"
