#!/bin/bash
# Sounds, new voices, bath house, and the scenes up to dinner. Output: Temp/third.log
cd "$(dirname "$0")/.."; exec > Temp/third.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -4; }
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity"); return "opened";'
E 'return CatchSound.Make();'
E 'return VoiceSound.MakeNew();'
E 'return RoomMaker.Make("BathHouse", false);'
E 'return MixerSetup.Refresh();'
E 'return await HallScene.Build();'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
echo "scripts without a file:"; grep -c '^--- !u!115 ' Assets/Scenes/*.unity | grep -v ":0"
echo "$(date +%T) THIRD DONE"
