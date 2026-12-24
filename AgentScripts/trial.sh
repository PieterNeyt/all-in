#!/bin/bash
# trial.sh Scene File Entry args seconds: plays one test script in one scene and tells the errors.
cd "$(dirname "$0")/.."; U="unity command --project-path ."
for i in $(seq 1 20); do $U editor.playmode get_scenario_status </dev/null | grep -q "^state: Idle" && break; $U editor.playmode stop_scenario </dev/null >/dev/null; sleep 2; done
$U script eval "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(\"Assets/Scenes/$1.unity\"); return 1;" </dev/null >/dev/null; $U console clear </dev/null >/dev/null
$U editor.playmode start_scenario </dev/null >/dev/null; sleep 8
$U script run --file AgentScripts/$2.cs --entry $3 --args "${4:-[]}" --timeout $5 </dev/null | grep -vE "^(diagnostics|compileMs|executeMs|assembly)" | cut -c1-900
$U console get --level error </dev/null | grep -oE '"(message|stackTrace)":"([^"\\]|\\.){0,250}' | sort | uniq -c | sort -rn | head -6
$U editor.playmode stop_scenario </dev/null >/dev/null
