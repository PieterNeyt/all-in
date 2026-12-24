#!/bin/bash
# run.sh <name> [what ...]: the demon and the planks outside Unity, from the present Assets with the files of worm over them.
export TEMP=C:/Users/neytp/AppData/Local/Temp/claude/s/326840413657/scratchpad
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$TEMP/worm"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets" "$TEMP/p"; cp -r "$root/Assets/Editor" "$root/Assets/Scripts" "$copy/Assets/"; cp -r "$here/../Assets/." "$copy/Assets/"
sed -i "s/\.lossyScale/.Scale()/" "$copy/Assets/Scripts/Walker.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Look.dll"
"$net" build "$here/Look.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Copy="$copy" -p:Out="$out" -p:Fix=1 2>&1 | grep -E "error" | sort -u | cut -c1-260
n=$1; shift; [ -f "$out/bin/Look.dll" ] && "$net" "$out/bin/Look.dll" "$TEMP/p" name=$n "$@"
