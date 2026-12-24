#!/bin/bash
# Whole games on build 2 with events, loot2 and the crypt, with the simulation of Round11/balance: bash Check/sim.sh game 300 1234 Spell+Welder+Crowbar+Dynamite [PerHead=1 Spell=15 ...] | rooms 400 124, see Sim/Program.cs.
# NOCRYPT=1 and NOEVENTS=1 leave them out. TREE=<folder with Assets> takes another game; BUILT=1 skips the building.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; r="$root/Drafts/Round11"; out="$(cygpath -m "${TEMP:-/tmp}")/round12/together-sim"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ -z "$BUILT" ]; then
  rm -rf "$out/copy" "$out/bin"; mkdir -p "$out/copy"; tree="$TREE"
  if [ -z "$tree" ]; then
    tree="$out/tree"; rm -rf "$tree"; mkdir -p "$tree/Assets"; cp -r "$r/Base/Assets/." "$tree/Assets/"; cp -r "$r/Contract/Assets/." "$tree/Assets/"
    for p in $(cat "$r/parts2.txt") ../Round12/events ../Round12/loot2 ../Round12/crypt; do
      [ -f "$r/$p/FIXES.md" ] && { (cd "$tree" && node "$root/AgentScripts/fixes.js" "$r/$p/FIXES.md" really > /dev/null) || exit 1; }
      [ -d "$r/$p/Assets" ] && cp -r "$r/$p/Assets/." "$tree/Assets/"
    done
  fi
  night="$tree/Assets/Scripts/Night"
  for f in LootSpawn BagRules NightRules Goods NightRing HunterSight HunterRules EventRules Quirks; do cp "$night/$f.cs" "$out/copy/"; done
  cp "$tree/Assets/Scripts/NpcGround.cs" "$r/Contract/Assets/Scripts/Night/RoomSpot.cs" "$out/copy/"
  { echo "using System;"; sed -n '/^public enum NightPhase/,/^public enum NightWhat/p' "$night/Night.cs" | grep -v NightWhat; echo "public static class Night { public const float Length = $(sed -n 's/.*const float Length = \(.*\);/\1/p' "$night/Night.cs" | tr -d '\r'); }"; } > "$out/copy/State.cs"
  echo "public static class CarryRules { public const int Slots = $(grep -o "Slots = [0-9]*" "$tree/Assets/Scripts/CarryRules.cs" | grep -o "[0-9]*"); }" >> "$out/copy/State.cs"
  "$net" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:Copy="$out/copy" -p:DefineConstants=BEFORE -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
fi
[ -f "$out/bin/Sim.dll" ] && "$net" "$out/bin/Sim.dll" "$here/night.txt" "$@"
