#!/bin/bash
# Draws the demon outside Unity: [FIX=0] look.sh <folder> <what ...>. FIX=0 is as he was in Merged2, that is without gore.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; root="$(cd "$r/../.." && pwd -W)"; folder="$1"; shift
out="$(cygpath -m "${TEMP:-/tmp}")/round11/gore-look${FIX:-1}"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$folder"; cp -r "$r/Merged2/Assets/Editor/." "$copy/Assets/Editor/"; cp -r "$r/Merged2/Assets/Scripts" "$copy/Assets/"
[ "${FIX:-1}" = 1 ] && { (cd "$copy" && { [ ! -d "$here/../Assets" ] || cp -r "$here/../Assets/." Assets/; } && { [ ! -f "$here/../FIXES.md" ] || node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really; }) || exit 1; }
sed -i "s/\.lossyScale/.Scale()/" "$copy/Assets/Scripts/Walker.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Look.dll"
"$net" build "$here/Look.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Copy="$copy" -p:Out="$out" -p:Fix=${FIX:-1} 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Look.dll" ] && "$net" "$out/bin/Look.dll" "$folder" "$@"
