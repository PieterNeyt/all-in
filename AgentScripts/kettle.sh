#!/bin/bash
# kettle.sh [quick]: everything of the kettle and its stair again, up to the scenes; quick leaves out the sounds and the hall. Output: Temp/kettle.log
cd "$(dirname "$0")/.."; exec > Temp/kettle.log 2>&1
E(){ echo "$(date +%T) > $1"; said=$(bash AgentScripts/ev.sh "$1" 12); echo "$said"; echo "$said" | grep -qiE "exception|status: (failed|error)|error CS" && echo STOPPED && exit 1; bash AgentScripts/ev.sh 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";' > /dev/null; }
E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";'
E 'return GeraldSetup.Models();'
[ "$1" = quick ] || E 'return RitualSound.Make("Kettle likes", "Kettle bang", "Kettle lights");'
E 'return RoomMaker.Make("Witch room", true);'
bash AgentScripts/night.sh $([ "$1" = quick ] && echo scene || echo hall)
tail -30 Temp/night.log
