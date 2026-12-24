#!/bin/bash
# Draws outside Unity how he leans over the bed: look.sh lean
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/seamless-look"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Editor"; cp -r "$r/Merged2/Assets/Editor/." "$copy/Assets/Editor/"; cp -r "$r/Merged2/Assets/Scripts" "$copy/Assets/"
sed -i "s/\.lossyScale/.Scale()/" "$copy/Assets/Scripts/Walker.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Look.dll"
"$net" build "$here/Look.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Look.dll" ] && nice -n 19 "$net" "$out/bin/Look.dll" "$here/../Pictures" "$@"
