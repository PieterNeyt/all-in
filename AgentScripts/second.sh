#!/bin/bash
# The doorways, the rooms of the castle, the sounds, castle and dinner again; not the hall. Output: Temp/second.log
cd "$(dirname "$0")/.."; exec > Temp/second.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -4; }
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity"); return "opened";'
E 'return DinnerSound.Make();'
E 'return VillainSound.Make();'
E 'return VoiceSound.MakeNew();'
E 'Shared.Doorway(); return Shared.TornDoorways().Length + " torn doorways";'
for r in "Entrance corridor" "Bent corridor" "Arched corridor" Library "Shrinking corridor" BathHouse "Chair room" "Clock room" "Portrait gallery" Kitchen TortureRoom; do E "return RoomMaker.Make(\"$r\", false);"; done
E 'return MixerSetup.Refresh();'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
echo "scripts without a file:"; grep -c '^--- !u!115 ' Assets/Scenes/*.unity | grep -v ":0"
echo "$(date +%T) SECOND DONE"
