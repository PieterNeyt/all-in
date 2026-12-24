#!/bin/bash
# Measures and draws how he moves, outside Unity: [FIX=0] look.sh <folder> <measure|sheet ...>. FIX=0 is as it was.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; folder="$1"; shift
out="$(cygpath -m "${TEMP:-/tmp}")/round11/mocap-look${FIX:-1}"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$folder"; cp -r "${BASE:-$r/Merged}/Assets/Editor/." "$copy/Assets/Editor/"; cp -r "${BASE:-$r/Merged}/Assets/Scripts" "$copy/Assets/"
if [ "${FIX:-1}" = 1 ]; then cp -r "$here/../Assets/." "$copy/Assets/"; else cp "${BASE:-$r/Merged}/Assets/Scripts/Night/DemonGait.cs" "$copy/Assets/Scripts/Night/DemonGait.cs"; fi
# TURN=1 also takes the film of turn, for "handover".
root="$(cd "$r/../.." && pwd -W)"; [ -z "$TURN" ] || (cd "$copy" && cp -r "$r/turn/Assets/." Assets/ && node "$root/AgentScripts/fixes.js" "$r/turn/FIXES.md" really Demon.cs) || exit 1
sed -i "s/\.lossyScale/.Scale()/" "$copy/Assets/Scripts/Walker.cs"
cp "$here/Draw.txt" "$copy/Draw.cs"; cp "$here/Rest.txt" "$copy/Rest.cs"; [ -z "$TURN" ] || { cp "$r/turn/Check/Rest.cs" "$copy/Rest.cs"; cp "$here/Handover.txt" "$copy/Handover.cs"; }; sed 's/float t = -from.y \/ way.y;/Floor.Asked++; float t = from.y - Floor.At(from.z);/' "$here/Stub.txt" > "$copy/Stub.cs"
cat >> "$copy/Stub.cs" <<'E2'
namespace UnityEngine { public class TextAsset : Object { public byte[] bytes; } public static class Resources { public static T Load<T>(string name) where T : TextAsset, new() => new T { bytes = System.IO.File.ReadAllBytes(System.Environment.GetEnvironmentVariable("MOVES") + "/" + name + ".bytes") }; } }
E2
export MOVES="$here/../Assets/Resources"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Look.dll"
"$net" build "$here/Look.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Copy="$copy" -p:Out="$out" -p:Turn=$TURN 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Look.dll" ] && "$net" "$out/bin/Look.dll" "$folder" "$@"
