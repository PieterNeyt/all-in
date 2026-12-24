#!/bin/bash
# Makes the sound of the trailer without the Editor: sound.sh <music.wav> <out.wav>. It comes out at -14 LUFS with peaks below -1 dB.
set -e
music="$(cygpath -am "$1")"; made="$(cygpath -am "$2")"
here="$(cd "$(dirname "$0")" && pwd -W)"; own="$(cd "$here/../.." && pwd -W)"
root="$here"; while [ ! -f "$root/ProjectSettings/ProjectVersion.txt" ]; do root="$(dirname "$root")"; done
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
out="$(cygpath -m "${TEMP:-/tmp}")/trailersound"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$here/sound/Sound.csproj" -v q -p:Root="$root" -p:Mine="$own/Assets/Editor/Trailer" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
"$D" "$out/bin/Sound.dll" "$here/plan.json" "$root" "$music" "$out/raw.wav"
Loud(){ "$F" -hide_banner -nostats -i "$1" -af ebur128=peak=true -f null - 2>&1 | sed -n '/Summary/,$p' | awk '/I:/{i=$2} /LRA:/{l=$2} /Peak:/{p=$2} END{print i, p, l}'; }
G=0
# The limiter takes a little away, so the gain is found in a few steps.
for step in 1 2 3 4; do
    "$F" -y -loglevel error -i "$out/raw.wav" -af "volume=${G}dB,aresample=192000,alimiter=limit=0.84:attack=3:release=60:level=disabled,aresample=48000" -c:a pcm_s16le "$made"
    read -r I P L <<< "$(Loud "$made")"
    G=$(awk -v g="$G" -v i="$I" 'BEGIN{print g + (-14 - i)}')
done
echo "$made: $I LUFS, true peak $P dB, range $L LU"
awk -v i="$I" -v p="$P" 'BEGIN{exit !(i > -14.6 && i < -13.4 && p <= -1)}' || { echo "Too loud or too soft."; exit 1; }
