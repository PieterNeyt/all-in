# bash AgentScripts/tour.sh Scene "Tune/prefix" seconds
U="unity command --project-path ."; cd /c/Users/neytp/UnityProjects/Hotel
for i in $(seq 1 20); do $U editor.playmode get_scenario_status </dev/null | grep -q "^state: Idle" && break; sleep 3; done
$U script eval "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(\"Assets/Scenes/$1.unity\"); return 1;" </dev/null | head -1
rm -f Temp/Shots/tour_*.png; $U console clear </dev/null >/dev/null; $U editor.playmode start_scenario </dev/null | head -1; sleep 6
$U script run --file AgentScripts/Tour.cs --entry Tour.Go --args "[\"$2\", \"tour\", $3]" --timeout 280 </dev/null | grep -v "^diag\|^compile\|^exec\|^assem" | cut -c1-220
$U console get --level error </dev/null | grep -oE '"(message|stackTrace)":"([^"\\]|\\.){0,330}' | sort | uniq -c | sort -rn | head -${4:-10}
$U editor.playmode stop_scenario </dev/null | head -1
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1); cd Temp/Shots; "$F" -y -loglevel error -start_number 0 -i tour_%02d.png -vf "scale=640:360,tile=3x${5:-4}" -frames:v 1 "tour $1.png"
