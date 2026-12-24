#!/bin/bash
# Does everything that stays still compile without the code on the list? First reach.sh. 28 errors come from one name (Volume) in two projects, also with nothing left out.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round12clean"; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"
for what in sure film; do for p in "Assembly-CSharp.csproj Assets/Scripts UNITY_EDITOR.*,DEVELOPMENT_BUILD" "Assembly-CSharp.csproj Assets/Scripts x" "Assembly-CSharp-Editor.csproj Assets/Scripts,Assets/Editor x"; do set -- $p
  echo "== without $what: $2 $3"; "$net/dotnet.exe" "$out/bin/Reach.dll" "$root" "$root/$1" x "$2" "$3" "$here/run-roots.txt" "$here/out-$what.txt" | grep -v "Volume'\|IEnumerable<Object>" | cut -c1-260; done; done
