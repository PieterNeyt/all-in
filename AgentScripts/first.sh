#!/bin/bash
# The scenes up to dinner again. "first.sh voices" also the voices. Output: Temp/first.log
cd "$(dirname "$0")/.."; exec > Temp/first.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -4; }
E 'return DinnerSound.Make();'
E 'return VillainSound.Make();'
[ "$1" = voices ] && E 'return VoiceSound.Make();' || E 'return VoiceSound.MakeNew();'
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity"); return "opened";'
if [ "$1" = models ]; then for f in Furniture FurnitureGame Shell; do echo "$(date +%T) > Interior.$f"; unity command --project-path . script run --timeout 580 --file AgentScripts/Interior.cs --entry Interior.$f </dev/null 2>&1 | cut -c1-300 | head -4; done; fi
E 'return MixerSetup.Refresh();'
E 'return await HallScene.Build();'
grep -q "error:" Temp/first.log && echo "STOPPED" && exit 1
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
echo "scripts without a file:"; grep -c '^--- !u!115 ' Assets/Scenes/*.unity | grep -v ":0"
echo "$(date +%T) FIRST DONE"
