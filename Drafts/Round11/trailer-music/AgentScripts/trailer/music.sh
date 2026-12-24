#!/bin/bash
# Makes the music of the trailer from music/timing.txt, without the Editor: music.sh <folder for the result>
# music.wav has peaks below -3 dB: the noises of the film still have to go on top of it.
set -e
here="$(cd "$(dirname "$0")" && pwd -W)"; own="$(cd "$here/../.." && pwd -W)"
root="$here"; while [ ! -f "$root/ProjectSettings/ProjectVersion.txt" ]; do root="$(dirname "$root")"; done
mkdir -p "$1"; to="$(cd "$1" && pwd -W)"
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
out="$(cygpath -m "${TEMP:-/tmp}")/trailermusic"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$here/music/Music.csproj" -v q -p:Root="$root" -p:Mine="$own/Assets/Editor/Trailer" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
"$D" "$out/bin/Music.dll" "$here/music/timing.txt" "$out/music.wav"
Loud(){ "$F" -hide_banner -nostats -i "$1" -af ebur128=peak=true -f null - 2>&1 | sed -n '/Summary/,$p' | awk '/I:/{i=$2} /LRA:/{l=$2} /Peak:/{p=$2} END{print i, p, l}'; }
G=0
# The limiter takes a little away, so the gain is found in a few steps.
for step in 1 2 3 4 5; do
    "$F" -y -loglevel error -i "$out/music.wav" -af "volume=${G}dB,aresample=192000,alimiter=limit=0.67:attack=3:release=80:level=disabled:latency=1,aresample=48000" -c:a pcm_s16le "$to/music.wav"
    read -r I P L <<< "$(Loud "$to/music.wav")"
    [ $step = 5 ] || G=$(awk -v g="$G" -v i="$I" 'BEGIN{print g + (-17 - i)}')
done
echo "music: $I LUFS, true peak $P dB, range $L LU, gain $G dB"
awk -v i="$I" -v p="$P" 'BEGIN{exit !(i > -17.6 && i < -16.4 && p <= -3)}' || { echo "Too loud or too soft."; exit 1; }
F="$F" node "$here/music/listen.mjs" "$here/music/timing.txt" "$to"
