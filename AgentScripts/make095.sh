#!/bin/bash
# What 0.9.5 added to models and sounds. make095.sh sounds|loot
cd "$(dirname "$0")/.."
E(){ echo "$(date +%T) > $1" | cut -c1-120; said=$(unity command --project-path . script eval --wait --timeout 580 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | cut -c1-300 | head -${2:-8}); echo "$said"
  echo "$said" | grep -qiE "exception|error CS|Error:" && echo "STOPPED" && exit 1; }
for part in "$@"; do case $part in
sounds) E 'return StepSound.Make("all").Length;'; E 'return CarSound.Make("all");'; E 'return BagSound.Make("all");'; E 'return ThingSound.Make("Camera flash", "Key picked up");'
  E 'return LootSound.Make();'; E 'return LootSound.Make("Loot clangs", "Loot thuds");'; E 'return RoomSound.Make("Door shuts");'; E 'return ShopSound.Make("Horn blows");';;
loot) E 'LootModels.All(); return "loot";';;
esac; done; echo MADE
