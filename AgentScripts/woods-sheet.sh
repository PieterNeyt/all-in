#!/bin/bash
# Makes the sounds of the woods without the Editor and lets them play through a whole visit: woods-sheet.sh <folder for woods.mp3> [names to make again]
# Needs one sound of the castle: CASTLE=<Assets/Sounds of a whole project>.
set -e
root="$(cd "$(dirname "$0")/.." && pwd -W)"; mkdir -p "$1"; to="$(cd "$1" && pwd -W)"; shift
: "${CASTLE:=$root/Assets/Sounds}"
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
out="$(cygpath -m "${TEMP:-/tmp}")/woodssheet"; mkdir -p "$out/Assets/Sounds"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$root/AgentScripts/woods-sheet/Woods.csproj" -v q -p:Root="$root" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
cd "$out"
"$D" bin/Woods.dll "$CASTLE" "$out" "$@"
for name in woods woods-calm; do echo "$name: $("$F" -hide_banner -nostats -i "$name.wav" -af ebur128=peak=true -f null - 2>&1 | sed -n '/Summary/,$p' | awk '/I:/{i=$2} /LRA:/{l=$2} /Peak:/{p=$2} END{print i " LUFS, range " l " LU, true peak " p " dB"}')"; done
"$F" -y -loglevel error -i woods.wav -b:a 192k "$to/woods.mp3"
"$F" -y -loglevel error -i woods.wav -filter_complex "showspectrumpic=s=1800x500:mode=combined:scale=log:fscale=log:legend=0:stop=9000" -frames:v 1 woods.png
