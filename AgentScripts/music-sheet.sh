#!/bin/bash
# Makes the music of the trips and of the last day without the Editor, and lets it play through a whole trip and a whole last day: music-sheet.sh <folder for the mp3s> [names to make again]
# Needs the sounds of the castle: CASTLE=<Assets/Sounds of a whole project>.
set -e
root="$(cd "$(dirname "$0")/.." && pwd -W)"; mkdir -p "$1"; to="$(cd "$1" && pwd -W)"; shift
: "${CASTLE:=$root/Assets/Sounds}"
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
out="$(cygpath -m "${TEMP:-/tmp}")/musicsheet"; mkdir -p "$out/Assets/Sounds"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$root/AgentScripts/music-sheet/Sheet.csproj" -v q -p:Root="$root" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
cd "$out"
"$D" bin/Sheet.dll "$CASTLE" "$out" "$@"
for name in trip-green trip-blue trip-red trip-landing trip-stop last-day; do
    # As loud as one listens to music, only for these files.
    "$F" -y -loglevel error -i "$name.wav" -af volume=11dB,alimiter=limit=0.9:level=disabled -b:a 192k "$to/music-$name.mp3"
    "$F" -y -loglevel error -i "$name.wav" -filter_complex "volume=11dB,showspectrumpic=s=1500x300:mode=combined:scale=log:fscale=log:legend=0:stop=9000" -frames:v 1 "$name.png"
    echo "$name: $("$F" -hide_banner -nostats -i "$name.wav" -af ebur128=peak=true -f null - 2>&1 | sed -n '/Summary/,$p' | awk '/I:/{i=$2} /LRA:/{l=$2} /Peak:/{p=$2} END{print i " LUFS, range " l " LU, true peak " p " dB"}')"
done
"$F" -y -loglevel error -i trip-green.png -i trip-blue.png -i trip-red.png -i last-day.png -filter_complex vstack=inputs=4 "$to/music-spectrum.png"
