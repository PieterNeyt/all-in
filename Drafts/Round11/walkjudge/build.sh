#!/bin/bash
# build.sh <friends|demon> <0|1>: 0 is the present Assets, 1 with the FIXES.md of the maker.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../.." && pwd -W)"; part=$1 fix=$2
out="$(cygpath -m "${TEMP:-/tmp}")/round11/judge-$part$fix"; copy="$out/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets/Editor"
cp -r "$root/Assets/Scripts" "$copy/Assets/"; cp -r "$root/Assets/Editor/Models" "$root/Assets/Editor/Trailer" "$copy/Assets/Editor/"; cp "$root"/Assets/Editor/*.cs "$copy/Assets/Editor/"
mkdir -p "$copy/Assets/Resources"; cp "$(find "$root/Assets" -name 'Demon moves.bytes' | head -1)" "$copy/Assets/Resources/"
maker=$([ $part = friends ] && echo walk || echo walk2)
if [ $fix = 1 ]; then (cd "$copy" && { [ ! -d "$here/../$maker/Assets" ] || cp -r "$here/../$maker/Assets/." Assets/; } && { [ ! -f "$here/../$maker/FIXES.md" ] || node "$root/AgentScripts/fixes.js" "$here/../$maker/FIXES.md" really; }) || exit 1; fi
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ $part = friends ]; then proj="$here/friends/Draw.csproj"; dll=Draw
else proj="$here/demon/Look.csproj"; dll=Look
# His lamps, shade and film are not needed to see him walk.
sed -i -e "/look\.Shade/d" -e "/ rim\b/d" -e "/(rim\./d" -e "/^        rim\./d" -e "/look\.Turn/d" "$copy/Assets/Editor/Models/Demon.cs"
sed -i "s/\.lossyScale/.Scale()/" "$copy/Assets/Scripts/Walker.cs"; cp "$here/demon/Draw.txt" "$copy/Draw.cs"; cp "$here/demon/Rest.txt" "$copy/Rest.cs"; sed 's/float t = -from.y \/ way.y;/Floor.Asked++; float t = from.y - Floor.At(from.z);/' "$here/demon/Stub.txt" > "$copy/Stub.cs"
cat >> "$copy/Stub.cs" <<'E2'
namespace UnityEngine { public class TextAsset : Object { public byte[] bytes; } public static class Resources { public static T Load<T>(string name) where T : TextAsset, new() => new T { bytes = System.IO.File.ReadAllBytes(System.Environment.GetEnvironmentVariable("MOVES") + "/" + name + ".bytes") }; } }
E2
fi
rm -f "$out/bin/$dll.dll"
"$net" build "$proj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" -p:Mine="$here/friends" -p:Fix=1 2>&1 | grep error | sort -u | cut -c1-300
ls "$out/bin/$dll.dll"
