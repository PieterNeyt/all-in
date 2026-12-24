#!/bin/bash
# Draws the demon outside Unity: look.sh <folder> what... (heads bodies scare walk count; quick is small and only the last stage)
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; folder="$1"; shift
out="$(cygpath -m "${TEMP:-/tmp}")/demonlook"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Scripts" "$folder"; cp -r "$root/Assets/Editor" "$copy/Assets/"; cp -r "$root/Assets/Scripts/Scares" "$root/Assets/Scripts/Face.cs" "$root/Assets/Scripts/Walker.cs" "$copy/Assets/Scripts/"
cp -r "$here/../Assets/." "$copy/Assets/"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/Look/Look.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | cut -c1-260
"$dotnet" "$out/bin/Look.dll" "$folder" "$@"
