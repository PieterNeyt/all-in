#!/bin/bash
# Makes the night: shared models, models, sounds, rooms, hall, scene. night.sh [from] with from = all, models, sounds, rooms, hall or scene. Output: Temp/night.log
cd "$(dirname "$0")/.."; from="${1:-models}"; mkdir -p Temp/Shots; exec > Temp/night.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; said=$(unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -12); echo "$said"
  echo "$said" | grep -qiE "exception|status: (failed|error)|error CS" && echo "$(date +%T) STOPPED" && exit 1
  unity command --project-path . script eval --timeout 300 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";' </dev/null > /dev/null 2>&1 || { echo "STOPPED could not save"; exit 1; }; }
case "$from" in all) n=0;; models) n=1;; sounds) n=2;; rooms) n=3;; hall) n=4;; scene) n=5;; *) echo "unknown $from"; exit 1;; esac
R(){ echo "$(date +%T) > $1.$2"; said=$(unity command --project-path . script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" </dev/null 2>&1 | sed 's/\\n/\n/g' | cut -c1-300 | head -8); echo "$said"
  echo "$said" | grep -qiE "exception|error CS" && echo "$(date +%T) STOPPED" && exit 1; E 'return "saved";'; }
if [ $n -le 0 ]; then
  E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
  R Make Friends; R Make Rest
  E 'return ScareModels.Make();'
  R Interior FurnitureGame; R Interior Shell
  E 'Shared.Doorway(); return Shared.TornDoorways().Length + " torn doorways";'
fi
if [ $n -le 1 ]; then
  E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
  E 'Bedroom.Things(); return "bedroom things";'
  E 'Hideouts.All(); return "hideouts";'
  E 'LootModels.All(); return "loot";'
  E 'return GeraldSetup.Models();'
  E 'return Demon.Build().name;'
fi
if [ $n -le 2 ]; then
  E 'return DemonSound.Make();'
  E 'return LootSound.Make();'
  E 'return ShopSound.Make();'
  E 'return ChairSound.Make();'
  E 'return ThunderSound.Make();'
  E 'return OddSound.Make();'
  E 'return CryptSound.Make();'
  E 'return RoomSound.Make("Room dining hall");'
  E 'return VoiceSound.MakeNew();'
fi
if [ $n -le 3 ]; then
  for r in "Bedroom" "Arched corridor" "Library" "BathHouse" "Chair room" "Portrait gallery" "Crypt" "Dining hall"; do E "return RoomMaker.Make(\"$r\", true);"; done
fi
[ $n -le 4 ] && E 'return await HallScene.Build();'
E 'return NightSetup.Build();'
echo "$(date +%T) NIGHT DONE"
