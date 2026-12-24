#!/bin/bash
# Whole games with the real rules in the real rooms: bash Check/sim.sh <before|after> <merged|demon50> <what> [...], see Program.cs.
# before: Drafts/Round11/Merged as it is; after: a copy with ../FIXES.md in it. The hunter: merged as it stood at 12:20, demon50 as BESLIST has him (5.0 m/s after the hour).
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; merged="$root/Drafts/Round11/Merged"
which=$1; hunter=$2; shift 2
out="$(cygpath -m "${TEMP:-/tmp}")/round11/balance-$which-$hunter"; mkdir -p "$out/copy" "$out/tree/Assets/Scripts/Night"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
night=Assets/Scripts/Night
for f in LootSpawn BagRules NightRules Goods NightRing Night Shop HunterSight; do cp "$merged/$night/$f.cs" "$out/tree/$night/"; done
if [ $which = after ]; then (cd "$out/tree" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; fi
for f in LootSpawn BagRules NightRules Goods NightRing HunterSight; do cp "$out/tree/$night/$f.cs" "$out/copy/"; done
{ echo "using System;"; sed -n '/^public enum NightPhase/,/^public enum NightWhat/p' "$out/tree/$night/Night.cs" | grep -v NightWhat; echo "public static class Night { public const float Length = $(sed -n 's/.*const float Length = \(.*\);/\1/p' "$out/tree/$night/Night.cs" | tr -d '\r'); }"; } > "$out/copy/State.cs"
echo "public static class CarryRules { public const int Slots = $(grep -o "Slots = [0-9]*" "$root/Assets/Scripts/CarryRules.cs" | grep -o "[0-9]*"); }" >> "$out/copy/State.cs"
cp "$here/Hunter/$hunter.cs" "$out/copy/HunterRules.cs"; cp "$root/Assets/Scripts/NpcGround.cs" "$root/Drafts/Round11/Contract/Assets/Scripts/Night/RoomSpot.cs" "$out/copy/"
rm -f "$out/bin/Sim.dll"
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:Copy="$out/copy" -p:DefineConstants=${which^^} -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Sim.dll" ] && "$dotnet" "$out/bin/Sim.dll" "$here/night.txt" "$@"
