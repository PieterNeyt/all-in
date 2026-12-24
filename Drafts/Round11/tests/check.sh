#!/bin/bash
# Compiles the tests outside Unity against the game with these parts: as in the editor, as in the test build, and as in the exe of the players.
#   bash Drafts/Round11/tests/check.sh castle net night loot rooms-a demon gerald StandIn
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/tests"
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
echo "== editor"; bash "$here/../check.sh" tests "$@" || exit 1
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
build() { # name
    echo "== $1"
    "$dotnet" build "$out/proj/$1.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$out/copy" -p:Out="$out/$1" 2>&1 | grep -E "error|Error|Fout|Elapsed" | sort -u | cut -c1-300
}
# The script of AgentScripts, against what was just made.
sed -e 's#<Compile Include="[^"]*"[^>]*/>##' -e "s#<ProjectReference[^>]*/>#<Compile Include=\"$here/AgentScripts/*.cs\" /><Reference Include=\"$out/Game/bin/netstandard2.1/Assembly-CSharp.dll\" />#" -e 's#<AssemblyName>[^<]*#<AssemblyName>Trial#' "$out/proj/Editor.csproj" > "$out/proj/Trial.csproj"
build Trial
# The csproj keeps its output in $(Out)/Game, so every one has an Out of its own.
sed -e 's#UNITY_EDITOR[A-Z0-9_]*;##g' -e 's#<DefineConstants>#<DefineConstants>ALLIN_TOUR;#' "$out/proj/Game.csproj" > "$out/proj/Tour.csproj"
build Tour
sed -e 's#UNITY_EDITOR[A-Z0-9_]*;##g' "$out/proj/Game.csproj" > "$out/proj/Players.csproj"
build Players
for one in Tour Players; do echo "$one has $(grep -ao "NightHands\|NightTour" "$out/$one/Game/bin/netstandard2.1/Assembly-CSharp.dll" | sort -u | tr '\n' ' ')"; done
