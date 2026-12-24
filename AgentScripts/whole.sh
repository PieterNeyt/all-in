#!/bin/bash
# Everything the parts up to the dinner need, models first, then rooms, then scenes, then the tests. "scenes" skips the models. Output: Temp/whole.log
cd "$(dirname "$0")/.."; what="$1"; exec > Temp/whole.log 2>&1
bash AgentScripts/go.sh; sleep 15; until unity command --project-path . script recompile_status </dev/null | grep -qE "status: (completed|up_to_date|failed)"; do sleep 3; done
unity command --project-path . script recompile_status </dev/null | grep -q "failed: true" && echo "STOPPED does not compile" && exit 1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-300 | head -${2:-4}; }
R(){ echo "$(date +%T) > $1.$2"; unity command --project-path . script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" ${3:+--args "$3"} </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-300 | head -${4:-8}; }
T(){ echo "$(date +%T) ##### $*"; bash AgentScripts/trial.sh "$@"; }
E 'return UnityEditor.EditorApplication.ExecuteMenuItem("Hotel/Grit of all surfaces");'
R ShadowQuality Make
if [ "$what" != scenes ]; then
  E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
  R Make Friends; R Make Rest
  E 'return ScareModels.Make();'
  R Interior FurnitureGame; R Interior Shell
  E 'Shared.Doorway(); return "ok doorway";'
  for r in "Bedroom" "Entrance corridor" "Arched corridor" "Library" "Shrinking corridor" "BathHouse" "Clock room" "Portrait gallery" "Dining hall"; do E "return RoomMaker.Make(\"$r\", true);" 2; done
fi
E 'return VoiceSound.Make();' 2
E 'return await HallScene.Build();'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
E 'return MenuScene.Build();' 1
for s in Hall Castle Dinner; do R Loose In "[\"$s\"]" 12; done
T Castle TryCastle TryCastle.Fast "[]" 300
T Dinner TryDinner TryDinner.Run "[]" 400
echo "$(date +%T) WHOLE DONE"
