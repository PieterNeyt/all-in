#!/bin/bash
# Compares every name of a sound or model that the code asks for with what the code makes, and checks the order of night.sh. Without Unity: names-check.sh [project with Assets/Sounds/Real]
cd "$(dirname "$0")/.." || exit 1; P=$(pwd -W); A=$(cd .. && pwd -W)
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"; B=$(ls -d "$D"/sdk/*/Roslyn/bincore | head -1); out=Temp/NamesCheck; mkdir -p $out
[ -d "$P/Assets/Sounds/Real" ] && R=$P || R=$A/all
# The references of the editor, as code-check.sh writes them down.
bash "$A/code-check.sh" "$P" > $out/check.txt
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/names.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/names.runtimeconfig.json
cp "$B"/Microsoft.CodeAnalysis.dll "$B"/Microsoft.CodeAnalysis.CSharp.dll $out/
"$D/dotnet.exe" "$B/csc.dll" -nologo -noconfig -o+ -langversion:latest -out:$out/names.dll @$out/names.rsp -r:$out/Microsoft.CodeAnalysis.dll -r:$out/Microsoft.CodeAnalysis.CSharp.dll AgentScripts/names-check/*.cs || exit 1
"$D/dotnet.exe" $out/names.dll "$P" "$A/check-out/$(basename "$P")/Assembly-CSharp-Editor.rsp" "${1:-$R}"
