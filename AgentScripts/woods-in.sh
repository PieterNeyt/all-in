#!/bin/bash
# Puts the woods into a scene Night that is already built, in the open editor of this folder. woods-in.sh [steps]: all of them, or only those named. Output: Temp/woods-in.log
cd "$(dirname "$0")/.." || exit 1
for step in ${*:-Glutton Land Trunk Hell Fold Screams Sounds Steps Mix Scene}; do
  before=$(grep -c " $step OK in " Temp/woods-in.log 2>/dev/null)
  said=$(unity command --project-path . script run --timeout 1200 --file AgentScripts/WoodsIn.cs --entry "WoodsIn.$step" </dev/null 2>&1)
  [ "$(grep -c " $step OK in " Temp/woods-in.log 2>/dev/null)" -gt "${before:-0}" ] || { echo "$said" | sed 's/\\n/\n/g' | head -20; echo "STOPPED at $step, see Temp/woods-in.log"; exit 1; }
  grep " $step OK in " Temp/woods-in.log | tail -1 | cut -c1-300
done
echo "THE WOODS ARE IN"
