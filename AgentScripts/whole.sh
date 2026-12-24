#!/bin/bash
# Everything the parts up to the dinner need, models first, then rooms, then scenes, then the tests. "scenes" skips the models. Output: Temp/whole.log
cd "$(dirname "$0")/.."; what="$1"; mkdir -p Temp/Shots; exec > Temp/whole.log 2>&1
bash AgentScripts/go.sh; sleep 15; until unity command --project-path . script recompile_status </dev/null | grep -qE "status: (completed|up_to_date|failed)"; do sleep 3; done
unity command --project-path . script recompile_status </dev/null | grep -q "failed: true" && echo "STOPPED does not compile" && exit 1
# New meshes only reach the disk when they are saved; without this a closed editor loses all but the first of every model.
S(){ unity command --project-path . script eval --timeout 300 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";' </dev/null > /dev/null 2>&1 || { echo "STOPPED could not save"; exit 1; }; }
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-300 | head -${2:-4}; }
R(){ echo "$(date +%T) > $1.$2"; unity command --project-path . script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" ${3:+--args "$3"} </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-300 | head -${4:-8}; }
T(){ echo "$(date +%T) ##### $*"; bash AgentScripts/trial.sh "$@"; }
E 'return UnityEditor.EditorApplication.ExecuteMenuItem("Hotel/Grit of all surfaces");'
R ShadowQuality Make
if [ "$what" != scenes ]; then
  E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
  R Make Friends; S; R Make Rest; S
  E 'return ScareModels.Make();'; S
  R Interior FurnitureGame; S; R Interior Shell; S
  E 'Shared.Doorway(); return "ok doorway";'; S
  for r in "Bedroom" "Entrance corridor" "Arched corridor" "Library" "Shrinking corridor" "BathHouse" "Clock room" "Portrait gallery" "Dining hall"; do E "return RoomMaker.Make(\"$r\", true);" 2; S; done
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
