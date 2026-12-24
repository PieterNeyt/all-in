#!/bin/bash
# wholemono.sh old|new [part of a name ...]: as whole.sh (run that first, it copies), but in the Mono of the editor, for the real times
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/fastslim"; u="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; net="$u/DotNetSdk/dotnet.exe"; lib="$u/MonoBleedingEdge/lib/mono/unityjit-win32"
export DOTNET_CLI_HOME="$out/home"; E="$out/whole$1/Assets/Editor"; dir="$out/mono$1"; mkdir -p "$dir"
[ "$1" = new ] && cp -r "$here/../Assets/." "$out/wholenew/Assets/"
skip=" RoomMaker RoomRays RoomBounce MeshPile Land Gore GeraldShop RoomPlaces "
{ for f in "$E"/Models/*.cs; do n="$(basename "$f" .cs)"; case "$n" in Grit*|TinyRoom*|Demon*|Loot*) continue;; esac; [[ "$skip" == *" $n "* ]] || echo "\"$f\""; done
  for f in "$here/Whole.cs" "$here/Stub.cs" "$E/CastleThings.cs" "$E/CellarThings.cs" "$E/CellarTunnel.cs" "$out/whole$1/Assets/Scripts/NpcGround.cs" "$out/whole$1/Assets/Scripts/Night/Goods.cs"; do echo "\"$f\""; done; } > "$dir/files.rsp"
"$net" "$(ls "$u"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll)" -nologo -nostdlib -noconfig -optimize+ -langversion:9.0 -nowarn:0108,0649,0660,0661,0162,0414,0067,1701,1702,0169,0219,9236 "-r:$lib/mscorlib.dll" "-r:$lib/System.dll" "-r:$lib/System.Core.dll" "-r:$lib/Facades/netstandard.dll" "-out:$dir/Whole.exe" "@$dir/files.rsp" | head -20
kind="$1"; shift; MONO_PATH="$lib;$lib/Facades" "$net" "$out/host/Host.dll" "$u/MonoBleedingEdge" "$dir/Whole.exe" "$out/$kind.mono.txt" "$@"
