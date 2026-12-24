#!/bin/bash
# Outside Unity, in the real lamps and bounced light: run.sh make before|after|both ; run.sh draw before|after <BathHouse|Chairs> <gain:r,g,b> <name:eye:target> ...   both = with light-rooms under it.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; root="$(cd "$r/../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/lookbath"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ "$1" = draw ]; then k=$2; room=$3; shift 3; mkdir -p "$here/../Pictures/$k"; exec "$net" "$out/$k/bin/Tool.dll" "$room" "$here/../Pictures/$k" "$@"; fi
copy="$out/$2/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$r/Merged/Assets/Editor" "$r/Merged/Assets/Scripts" "$copy/Assets/"; cp "$r/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
put() { (cd "$copy" && node "$root/AgentScripts/fixes.js" "$1/FIXES.md" really) || exit 1; cp -r "$1/Assets/." "$copy/Assets/"; }
[ "$2" = both ] && put "$r/light-rooms"
[ "$2" != before ] && put "$here/.."
# The stub of bright, with the one sum that light-rooms needs besides.
sed -e 's#public struct Vector3Int {#public struct Vector3Int { public static Vector3Int RoundToInt(Vector3 p) => new Vector3Int((int)System.MathF.Round(p.x), (int)System.MathF.Round(p.y), (int)System.MathF.Round(p.z));#' "$here/../../bright/Check/Stub.cs" > "$out/$2/Stub.cs"
"$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out/$2" -p:After=1 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -20
