#!/bin/bash
# Everything again after a change to rooms or hall, in the order in which it hangs together. Output: Temp/rebuild.log
cd "$(dirname "$0")/.."
E(){ date +%T; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -iE "Made|error|exception|^ok|doors,|Hall|scene" | cut -c1-400 | head -8; }
exec > Temp/rebuild.log 2>&1
E 'Shared.Doorway(); return "ok doorway";'
for r in "Bedroom:false" "Entrance corridor:false" "Bent corridor:false" "Arched corridor:false" "Library:false" "Shrinking corridor:false" "BathHouse:false" "Chair room:false" "Clock room:false" "Portrait gallery:false" "Dining hall:false"; do E "return RoomMaker.Make(\"${r%%:*}\", ${r##*:});"; done
E 'VoiceSound.Make(); return "ok voices";'
E 'return await HallScene.Build();'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
date +%T; echo ALL DONE
