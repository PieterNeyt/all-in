#!/bin/bash
# The events outside Unity, on Drafts/Round11/Merged2 with ../FIXES.md in it: bash Check/run.sh rules | hunter [nights]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; merged="$root/Drafts/Round11/Merged2/Assets"; what=$1; shift
out="$(cygpath -m "${TEMP:-/tmp}")/round12/events-$what"; rm -rf "$out/tree" "$out/copy" "$out/bin"; mkdir -p "$out/tree/Assets/Editor" "$out/tree/Assets/Scripts" "$out/copy"
cp -r "$merged/Scripts/Night" "$out/tree/Assets/Scripts/"; cp "$merged/Editor/NightSetup.cs" "$out/tree/Assets/Editor/"
(cd "$out/tree" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
night="$out/tree/Assets/Scripts/Night"
{ echo "using System;"; sed -n '/^public enum NightPhase/,/^public enum NightWhat/p' "$night/Night.cs" | grep -v NightWhat; } > "$out/copy/State.cs"
[ $what = rules ] && echo "public static class Night { public const float Length = 300f; } public enum StashKind : byte { Open, Inside, Below, Behind }" >> "$out/copy/State.cs"
cp "$here/../Assets/Scripts/Night/EventRules.cs" "$night/NightRules.cs" "$out/copy/"
[ $what = rules ] && cp "$night/NightRing.cs" "$night/LootSpawn.cs" "$night/Goods.cs" "$out/copy/"
[ $what = hunter ] && cp "$night/HunterRules.cs" "$night/HunterSight.cs" "$root/Assets/Scripts/NpcGround.cs" "$root/Drafts/Round11/Contract/Assets/Scripts/Night/RoomSpot.cs" "$out/copy/" && cp "$root/Drafts/Round11/hunter/Check/Sim/"{Engine,World,Person,Program}.cs "$out/copy/" && node "$here/Hunter/patch.js" "$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/${what^}/${what^}.csproj" -c Release -v q -nodeReuse:false -p:Copy="$out/copy" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ $what = hunter ] && set -- "$root/Drafts/Round11/hunter/Check/night.txt" "$@"
"$dotnet" "$out/bin/${what^}.dll" "$@"
