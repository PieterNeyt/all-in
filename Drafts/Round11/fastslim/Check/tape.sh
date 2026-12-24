#!/bin/bash
# tape.sh : runs the makers of the game as it is now outside Unity, and writes down what is asked of Slim in <temp>/fastslim/tape.bin
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/fastslim"; root="$(cd "$here/../../../.." && pwd -W)"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ -z "$FAST" ]; then rm -rf "$out/copy"; mkdir -p "$out/copy/Assets"; cp -r "$root/Assets/Editor" "$root/Assets/Scripts" "$out/copy/Assets/"; fi
cp "$here/OldSlim.txt" "$out/OldSlim.cs"
cp "$out/OldSlim.cs" "$out/copy/Assets/Editor/Models/Slim.cs"
sed -i -e 's|^        (this.poses, points, this.normals|        tape = Tape.Shape(poses, normals, paints, triangles);\n&|' -e 's|^    public int Count { get; private set; }|&\n    int tape;|' \
 -e 's|^        while (Count > fewest \&\& heap.Any|        Tape.To(tape, error, fewest);\n&|' -e 's|^        for (int t = 0; t < isGone.Length; t++) if (!isGone\[t\] \&\& groupSize|        Tape.Sweep(tape, size);\n&|' \
 -e 's|^        var left = new List<int>(Count \* 3);|        Tape.Triangles(tape);\n&|' -e 's|^        var weight = new float\[points.Length\];|        Tape.Soften(points, normals, triangles);\n&|' "$out/copy/Assets/Editor/Models/Slim.cs"
grep -c "Tape\." "$out/copy/Assets/Editor/Models/Slim.cs"
"$net" build "$here/Tape.csproj" -nodeReuse:false -maxcpucount:4 -v q -p:Copy="$out/copy" -p:Out="$out/tape" 2>&1 | grep error | sort -u | cut -c1-240 | head -30
TAPE="$out/tape.bin" "$net" "$out/tape/bin/Tape.dll" "$@"
