#!/bin/bash
# Makes the whole sound of the trailer from plan.json, without the Editor: score.sh <out.wav>. It comes out at -14 LUFS with peaks below -1 dB, and measure.mjs checks it.
set -eo pipefail
mkdir -p "$(dirname "$1")"; made="$(cygpath -am "$1")"
here="$(cd "$(dirname "$0")" && pwd -W)"; own="$(cd "$here/../.." && pwd -W)"
root="$here"; while [ ! -f "$root/ProjectSettings/ProjectVersion.txt" ]; do root="$(dirname "$root")"; done
PLAN="$(cygpath -am "${PLAN:-$here/plan.json}")"; TRAILER="$(cygpath -am "${TRAILER:-$own}")"
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
out="$(cygpath -m "${TEMP:-/tmp}")/trailerscore15"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$here/score/Voices.csproj" -v q -p:Root="$root" -p:Trailer="$TRAILER" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | { grep -E "error|rror\(s\)" || true; } | sort -u | cut -c1-260
"$D" "$out/bin/Voices.dll" "$PLAN" "$out"
node "$here/score/score.mjs" "$PLAN" "$root" "$out" "$out/raw.wav" "$(cygpath -am "${MUSIC:-$here/music.wav}")"
Loud(){ "$F" -hide_banner -nostats -i "$1" -af ebur128=peak=true -f null - 2>&1 | sed -n '/Summary/,$p' | awk '/I:/{i=$2} /LRA:/{l=$2} /Peak:/{p=$2} END{print i, p, l}'; }
G=0
# The limiter takes a little away, so the gain is found in a few steps.
for step in 1 2 3 4 5; do
    "$F" -y -loglevel error -i "$out/raw.wav" -af "volume=${G}dB,aresample=192000,alimiter=limit=0.8:attack=3:release=80:level=disabled:latency=1,aresample=48000" -c:a pcm_s16le "$made"
    read -r I P L <<< "$(Loud "$made")"
    [ $step = 5 ] || G=$(awk -v g="$G" -v i="$I" 'BEGIN{print g + (-14 - i)}')
done
echo "$made: $I LUFS, true peak $P dB, range $L LU, gain $G dB"
awk -v i="$I" -v p="$P" 'BEGIN{exit !(i > -14.6 && i < -13.4 && p <= -1)}' || { echo "Too loud or too soft."; exit 1; }
node "$here/score/measure.mjs" "$PLAN" "$out/raw.json" "$made"
