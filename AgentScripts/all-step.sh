#!/bin/bash
# Compiles and builds what is new: hall, rooms by name, network, menu.
cd "$(dirname "$0")/.."
U="unity command --project-path ."
bash AgentScripts/go.sh
$U script run --timeout 580 --file AgentScripts/Interior.cs --entry Interior.Shell </dev/null | cut -c1-200 | grep triangles
bash AgentScripts/hall.sh
for room in "$@"; do echo "=== $room"; bash AgentScripts/room.sh $room 2>&1 | cut -c1-300 | grep -vE "^ +ok|height 0,0|m2, "; done
$U script eval --timeout 100 'NetSetup.MakePrefabs(); return "net";' </dev/null | head -c 800
$U script eval --timeout 500 'return MenuScene.Build();' </dev/null | head -c 1500
$U capture game_view --output-path Temp/Shots/menu.png </dev/null >/dev/null
echo "errors:"; $U console get --level error </dev/null | grep -oE '"message":"[^"]{0,260}' | sort | uniq -c | head
