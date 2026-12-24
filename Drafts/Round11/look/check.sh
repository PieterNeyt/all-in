#!/bin/bash
# Compiles NightLook.cs outside Unity against all parts of the game: bash Drafts/Round11/look/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/look"
echo "== game and editor"; bash "$here/../check.sh" look $(cat "$here/../parts.txt") || exit 1
sed -e 's#<Compile Include="[^"]*"[^>]*/>##' -e "s#<ProjectReference[^>]*/>#<Compile Include=\"$here/AgentScripts/*.cs\" /><Reference Include=\"$out/Game/bin/netstandard2.1/Assembly-CSharp.dll\" />#" -e 's#<AssemblyName>[^<]*#<AssemblyName>Look#' "$out/proj/Editor.csproj" > "$out/proj/Look.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
echo "== NightLook"; "C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/proj/Look.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$out/copy" -p:Out="$out/Look" 2>&1 | grep -E "error|Error|Fout|Elapsed" | sort -u | cut -c1-300
