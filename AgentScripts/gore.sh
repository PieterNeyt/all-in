#!/bin/bash
# gore.sh [groups]: makes the new loot again, all of it or only these groups (Gore Curious Dead Stately Last), shows it in the open Overview, and puts its pictures in Temp/Shots/gore.
cd "$(dirname "$0")/.."
bash AgentScripts/go.sh
unity command --project-path . script run --file AgentScripts/ShowGore.cs --entry ShowGore.Go --args "[\"$*\"]" --timeout 500 2>&1 | grep -vE "diagnostics|Ms:|assembly" | cut -c1-300
