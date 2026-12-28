#!/bin/bash
# The clock room and the shrinking corridor in the nights: rooms, doll castle, night.
cd "$(dirname "$0")/.."
for m in 'RoomMaker.Make("Clock room", true); return "clock";' 'RoomMaker.Make("Shrinking corridor", true); return "corridor";' 'DollCastle.Build(); return "doll castle";' 'return NightSetup.Build() + TripSetup.Build();'; do
  echo "$(date +%T) > $m"; said=$(unity command --project-path . script eval --wait --timeout 580 "$m" </dev/null 2>&1 | cut -c1-500); echo "$said" | tail -2
  echo "$said" | grep -qiE "exception|error CS|Error:" && echo STOPPED && exit 1
done; echo MADE
