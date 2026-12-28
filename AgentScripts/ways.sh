#!/bin/bash
# The corridors of the nights by themselves: makes them, takes pictures in ../show/ways-*.png, and measures whether the ones that bend flicker. ways.sh [make|show|jumps], or nothing for all. Not while playing.
cd "$(dirname "$0")/.."
R(){ unity command --project-path . script run --timeout 580 --file AgentScripts/TryWays.cs --entry "TryWays.$1" ${2:+--args "$2"} </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400; }
what="${1:-all}"
if [ "$what" = all ] || [ "$what" = make ]; then
  bash AgentScripts/go.sh
  unity command --project-path . script eval --timeout 580 'ThroatModels.Make(); Hideouts.All(); return "small models";' </dev/null | tail -3
  for r in "Gullet" "Corkscrew" "Cliff" "Split stairs" "Laundry corridor" "Boot corridor" "Dungeon corridor" "Breathing corridor" "Mirror corridor" "Arched corridor" "Shrinking corridor" "Bent corridor" "Entrance corridor" "Upside room"; do R Make "[\"$r\"]"; done
fi
if [ "$what" = all ] || [ "$what" = show ]; then R Show; fi
if [ "$what" = all ] || [ "$what" = jumps ]; then R Jumps; fi
