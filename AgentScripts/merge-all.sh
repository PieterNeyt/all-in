#!/bin/bash
# Puts all parts of the rounds 13 and 14 into Assets and makes the scenes again. merge-all.sh [code|trip|night]   Output: Temp/merge.log
cd "$(dirname "$0")/.."; exec > Temp/merge.log 2>&1
bash Drafts/Round13/people.sh; bash Drafts/Round13/merge.sh $(cat Drafts/Round13/order.txt) | tail -12; grep -q "^MERGED" <(tail -3 Temp/merge.log) || { echo STOPPED; exit 1; }
E(){ echo "== $1 $(date +%T)"; timeout 900 unity command --project-path . script eval --timeout 880 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | cut -c1-500 | head -${2:-14}; }
E 'UnityEditor.AssetDatabase.Refresh(); return "ok";' 3; bash AgentScripts/go.sh
[ "$1" = code ] && exit
E 'ThroatModels.Make(); LifeModels.Make(); LifeSound.Make(); FeelModels.Make(); FeelSound.Make(); Bedroom.HomeThings(); return "small models";' 5
E 'return GeraldSetup.Models();'
E 'return VoiceSound.MakeNew();'
E 'MixerSetup.Refresh(); return "mixer";' 3
[ "$1" = trip ] || E 'return NightSetup.Build();' 40
[ "$1" = night ] || E 'return TripSetup.Build();'
E 'return MenuScene.Build();'
E 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";' 3
grep -q "RUNTIME_EXCEPTION\|error CS" Temp/merge.log && { echo "STOPPED: something was not made"; exit 1; }; echo "END $(date +%T)"
