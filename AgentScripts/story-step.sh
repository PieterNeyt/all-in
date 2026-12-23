#!/bin/bash
# Builds the hall with the story and plays it fast. "play" as first word skips the building.
cd "$(dirname "$0")/.."
U="unity command --project-path ."
$U console clear </dev/null >/dev/null
if [ "$1" != play ]; then $U script eval --timeout 570 'return await HallScene.Build();' </dev/null | head -c 700; echo; fi
$U script eval 'UnityEngine.Time.timeScale = 1f; UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Hall.unity"); return "open";' </dev/null | head -1
$U editor.playmode start_scenario </dev/null | head -1
for i in $(seq 1 40); do $U script eval 'return UnityEngine.Application.isPlaying && UnityEngine.Time.timeSinceLevelLoad > 3f;' </dev/null 2>/dev/null | grep -qi true && break; sleep 2; done
$U script run --file AgentScripts/TryStory.cs --entry TryStory.Run --args '[4, 420]' --timeout 220 </dev/null | cut -c1-230
$U capture game_view --output-path Temp/Shots/story1.png </dev/null >/dev/null
echo "errors:"; $U console get --level error </dev/null | grep -oE '"message":"[^"]{0,400}' | sort | uniq -c | head
$U editor.playmode stop_scenario </dev/null | head -1
