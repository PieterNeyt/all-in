#!/bin/bash
# A host and a guest without a build: the second one is a virtual player of Multiplayer Play Mode. Both run TryHeart.Together. Output: Temp/Shots/heart_host.txt and, in the folder of the clone, heart_guest.txt.
cd "$(dirname "$0")/.."; U="unity command --project-path ."; A=Assets/Settings/PlayMode/NetTest.asset
$U script eval 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity"); return 1;' </dev/null >/dev/null

$U editor.playmode set_active_scenario --path $A </dev/null
$U editor.playmode start_scenario </dev/null
for i in $(seq 1 60); do sleep 4; s=$($U editor.playmode get_scenario_status </dev/null); clone=$(echo "$s" | grep -oE '[A-Za-z]:[^",]*Library[/\\]+VP[/\\]+[^", ]+' | head -1); clone=$(echo "$clone" | tr -s "\\\\" /); [ -n "$clone" ] && break; done
echo "$s"; echo "clone: $clone"; [ -n "$clone" ] || { $U editor.playmode stop_scenario </dev/null; exit 1; }
F="$(pwd -W)/AgentScripts/TryHeart.cs"
for i in $(seq 1 40); do $U editor.playmode get_scenario_status </dev/null | grep -q "^playMode: playing" && break; sleep 3; done; sleep 4; rm -f Temp/Shots/heart_host.txt
$U script run --file "$F" --entry TryHeart.Together --args "[true]" --timeout 300 </dev/null > Temp/two_host.log 2>&1 & h=$!
for i in $(seq 1 60); do grep -q "on the network" Temp/Shots/heart_host.txt 2>/dev/null && break; sleep 1; done; unity command --project-path "$clone" script run --file "$F" --entry TryHeart.Together --args "[false]" --timeout 300 </dev/null > Temp/two_guest.log 2>&1 & g=$!
wait $h $g; tail -60 Temp/two_host.log | cut -c1-260; echo ======; tail -60 Temp/two_guest.log | cut -c1-260
for w in . "$clone"; do echo "errors of $w"; unity command --project-path "$w" console get --level error </dev/null | grep -oE '"(message|stackTrace)":"([^"\\]|\\.){0,250}' | sort | uniq -c | sort -rn | head -6; done
$U editor.playmode stop_scenario </dev/null; sleep 3; $U editor.playmode set_active_scenario --path Assets/Settings/PlayMode/Solo.asset </dev/null
