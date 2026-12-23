#!/bin/bash
# After changes to walls, rooms, castle or story: all models and scenes again, in the order in which they hang together. Output: Temp/everything.log
cd "$(dirname "$0")/.."; exec > Temp/everything.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-500 | head -10; }
E 'Shared.Doorway(); return "ok doorway";'
for r in Bedroom "Entrance corridor" "Bent corridor" "Arched corridor" Library "Shrinking corridor" BathHouse "Chair room" "Clock room" "Portrait gallery" "Dining hall" Kitchen TortureRoom; do E "return RoomMaker.Make(\"$r\", true);"; done
E 'VoiceSound.Make(); return "ok voices";'
E 'return NightSound.Make();'
E 'return EndingSound.Make();'
E 'return MixerSetup.Refresh();'
echo "$(date +%T) > film models"; bash AgentScripts/opening.sh 2>&1 | tail -15 | cut -c1-300
E 'return await HallScene.Build();'
E 'return CastleSetup.Build();'
E 'DinnerSetup.Build(); return "ok dinner";'
E 'return MenuScene.Build();'
E 'return CellarSetup.Rooms();'
E 'CellarSetup.Build(); return "ok cellar";'
E 'BelowSetup.Build(); return "ok below";'
E 'return EscapeSetup.Build();'
E 'return HomeSetup.Build();'
unity command --project-path . script run --file AgentScripts/AutoLevel.cs --entry AutoLevel.Make </dev/null | head -3
echo "scripts without a file:"; grep -c '^--- !u!115 ' Assets/Scenes/*.unity | grep -v ":0"
echo "$(date +%T) EVERYTHING DONE"
