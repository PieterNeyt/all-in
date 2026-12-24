#!/bin/bash
# As friends/Check, on the present Assets: [FIX=0] draw.sh <folder> motion|own|strips|clip [what ...]. FIX=0 is as it was.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; fix="${FIX:-1}"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/walk-draw$fix"; copy="$out/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$1"
cp -r "$root/Assets/Scripts" "$copy/Assets/"; cp -r "$root/Assets/Editor/Models" "$root/Assets/Editor/Trailer" "$copy/Assets/Editor/"; cp "$root"/Assets/Editor/*.cs "$copy/Assets/Editor/"
[ "$fix" = 1 ] && { (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; }
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Draw.dll"
nice -n 19 "$net" build "$here/Draw.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" -p:Mine="$here" -p:Fix="$fix" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Draw.dll" ] && nice -n 19 "$net" "$out/bin/Draw.dll" "$@"
