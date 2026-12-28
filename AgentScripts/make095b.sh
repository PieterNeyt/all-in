#!/bin/bash
# What the minion and Gerald added in 0.9.5: models, voices and the bedroom, and then the night again. make095b.sh models|voices|bedroom|night
cd "$(dirname "$0")/.."
E(){ echo "$(date +%T) > $1" | cut -c1-120; said=$(unity command --project-path . script eval --wait --timeout 580 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | cut -c1-400 | head -12); echo "$said"
  echo "$said" | grep -qiE "exception|error CS|Error:" && echo "STOPPED" && exit 1; }
for part in "$@"; do case $part in
models) E 'return GeraldSetup.Models();'; E 'return GeraldParts.All().Length;'; E 'return MinionModels.All().Length;'; E 'return MinionSound.Make("all");';;
voices) E 'return VoiceSound.MakeNew();';;
bedroom) E 'RoomMaker.Make("Bedroom", true); return "bedroom";';;
night) E 'return MixerSetup.Refresh();'; E 'return NightSetup.Build() + TripSetup.Build();';;
esac; done; echo MADE
