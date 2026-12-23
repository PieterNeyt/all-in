#!/bin/bash
# The dining hall, the scenes and a test round. Output: Temp/fourth.log
cd "$(dirname "$0")/.."; exec > Temp/fourth.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -4; }
T(){ echo "$(date +%T) ##### $*"; bash AgentScripts/trial.sh "$@"; }
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity"); return "opened";'
E 'return VoiceSound.MakeNew();'
E 'return MixerSetup.Refresh();'
E 'return RoomMaker.Make("Dining hall", true);'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
E 'return MenuScene.Build();'
grep -q "error:" Temp/fourth.log && echo STOPPED && exit 1
T Castle TryLate TryLate.Run '["open",3,true]' 150
T Castle TryLate TryLate.Run '["cubicle"]' 150
T Dinner TryDinner TryDinner.Run "[]" 400
T Castle TryCastle TryCastle.Fast "[]" 300
echo "scripts without a file:"; grep -c '^--- !u!115 ' Assets/Scenes/*.unity | grep -v ":0"
echo "$(date +%T) FOURTH DONE"
