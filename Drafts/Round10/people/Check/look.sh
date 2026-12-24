#!/bin/bash
# Draws the five outside Unity: look.sh before|after <folder> what... (nerd belly tourist bro host all hands down count joints others quick)
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; which=$1; folder="$2"; shift 2
out="$(cygpath -m "${TEMP:-/tmp}")/peoplelook-$which"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets" "$folder"; cp -r "$root/Assets/Editor" "$copy/Assets/"
if [ $which = after ]; then cp -r "$here/../Assets/." "$copy/Assets/"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; fi
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/Look/Look.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | cut -c1-260
"$dotnet" "$out/bin/Look.dll" "$folder" "$@"
