#!/bin/bash
# Measures and draws how he moves, outside Unity: [FIX=0] look.sh <folder> <measure|sheet ...>. FIX=0 is as it was.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; folder="$1"; shift
out="$(cygpath -m "${TEMP:-/tmp}")/round11/gait-look${FIX:-1}"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$folder"; cp -r "$r/Merged/Assets/Editor/." "$copy/Assets/Editor/"; cp -r "$r/Merged/Assets/Scripts" "$copy/Assets/"
if [ "${FIX:-1}" = 1 ]; then cp -r "$here/../Assets/." "$copy/Assets/"; else cp "$here/before.txt" "$copy/Assets/Scripts/Night/DemonGait.cs"; fi
sed -i "s/\.lossyScale/.Scale()/" "$copy/Assets/Scripts/Walker.cs"
cp "$r/caught/Check/Draw.cs" "$r/caught/Check/Rest.cs" "$copy/"; sed 's/float t = -from.y \/ way.y;/Floor.Asked++; float t = from.y - Floor.At(from.z);/' "$r/caught/Check/Stub.cs" | sed 's/public static float SmoothStep(/public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; } public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t); &/' > "$copy/Stub.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Look.dll"
"$net" build "$here/Look.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Look.dll" ] && "$net" "$out/bin/Look.dll" "$folder" "$@"
