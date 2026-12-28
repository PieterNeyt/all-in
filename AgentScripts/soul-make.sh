#!/bin/bash
# Makes what belongs to the soul and the scene again: soul-make.sh [scene]. Output: Temp/soul.log
cd "$(dirname "$0")/.."; mkdir -p Temp/Shots; exec > Temp/soul.log 2>&1
E(){ echo "$(date +%T) > $1" | cut -c1-110; said=$(unity command --project-path . script eval --timeout 590 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-400 | head -20); echo "$said"
  echo "$said" | grep -qiE "exception|status: (failed|error)|error CS" && echo "$(date +%T) STOPPED" && exit 1; }
if [ "$1" != scene ]; then
  E 'return SoulSetup.Models();'
  E 'return SoulSound.Make("all");'
fi
E 'UnityEditor.AssetDatabase.SaveAssets(); return "saved";'
E 'return NightSetup.Build();'
echo "$(date +%T) SOUL DONE"
