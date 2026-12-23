#!/bin/bash
# Makes the hall again: the scene, and pictures of it. "models" also makes its models.
cd "$(dirname "$0")/.."
mkdir -p Temp/Shots
R(){ unity command --project-path . script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" ${3:+--args "$3"} < /dev/null | grep -vE "^(compileMs|executeMs|assemblyName|entry|diagnostics)"; }
if [ "$1" = models ]; then R Interior Furniture; R Interior FurnitureGame; R Interior Shell; fi
unity command --project-path . script eval --timeout 570 'return await HallScene.Build();' < /dev/null
bash AgentScripts/look.sh
