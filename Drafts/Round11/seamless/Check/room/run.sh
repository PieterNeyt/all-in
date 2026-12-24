#!/bin/bash
# The bedroom from the pillow, outside Unity.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/seamless-room"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$r/Merged2/Assets/Editor" "$r/Merged2/Assets/Scripts" "$copy/Assets/"; cp "$r/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
"$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:After=1 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -20
nice -n 19 "$net" "$out/bin/Tool.dll" Bedroom "$here/../../Pictures"
