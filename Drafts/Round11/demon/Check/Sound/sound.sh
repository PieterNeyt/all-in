#!/bin/bash
# Makes the sounds with the real code, outside Unity, in %TEMP%/demonsound/run, and measures them.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../../.." && pwd -W)"; mine="$(cd "$here/../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/demonsound"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
mkdir -p "$out/run/Assets/Sounds"
"$dotnet" build "$here/Sound.csproj" -c Release -v q -nodeReuse:false -p:Root="$root" -p:Mine="$mine" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | head
(cd "$out/run" && "$dotnet" "$out/bin/Sound.dll" "Demon screams" "Demon breath" "Demon step" "Demon horns" "Demon growls")
for f in "$out/run/Assets/Sounds/"*.wav; do echo "$(basename "$f")"; ffmpeg -hide_banner -i "$f" -af "volumedetect,astats=measure_perchannel=none" -f null - 2>&1 | grep -E "Duration|mean_volume|max_volume|Flat factor|Peak count" | sed 's/.*\] //'; done
