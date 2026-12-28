#!/bin/bash
# trial.sh Scene File Entry args seconds: plays one test script in one scene and tells the errors. With PACE=<file> the frame times come in that file, see Pace.cs.
cd "$(dirname "$0")/.."; U="unity command --project-path ."
for i in $(seq 1 20); do $U editor.playmode get_scenario_status </dev/null | grep -q "^playMode: stopped" && break; $U editor.playmode stop </dev/null >/dev/null; sleep 2; done
$U script eval "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(\"Assets/Scenes/$1.unity\"); return 1;" </dev/null >/dev/null; $U console clear </dev/null >/dev/null
$U editor.playmode start_scenario </dev/null >/dev/null
for i in $(seq 1 60); do sleep 3; $U editor.playmode get_scenario_status </dev/null | grep -q "^playMode: playing" && break; done; sleep 4
[ -n "$PACE" ] && $U script run --file AgentScripts/Pace.cs --entry Pace.Begin --args "[\"$PACE\"]" --timeout 60 </dev/null >/dev/null
# One file is compiled: with the other parts of the same class and the helper that deals tasks.
all="AgentScripts/$2.cs $(grep -lE "partial class $2\b" AgentScripts/*.cs | grep -v "/$2.cs")"; grep -q "ChoreDealer\." $all && all="$all AgentScripts/ChoreDealer.cs"
mkdir -p Temp; { cat $all | tr -d '\r' | grep -hE "^using [^(]*;" | sort -u; cat $all | tr -d '\r' | sed -e '1s/^\xEF\xBB\xBF//' | grep -vE "^using [^(]*;"; } > Temp/$2.cs
$U script run --file Temp/$2.cs --entry $3 --args "${4:-[]}" --timeout $5 </dev/null | grep -vE "^(diagnostics|compileMs|executeMs|assembly)" | cut -c1-900
$U console get --level error </dev/null | grep -oE '"(message|stackTrace)":"([^"\\]|\\.){0,250}' | sort | uniq -c | sort -rn | head -12
$U editor.playmode stop </dev/null >/dev/null
