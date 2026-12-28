#!/bin/bash
# Goes through the woods with 1, 2 and 4 players by the real WoodsRules, without Unity: somebody lets go, drops out, is too late.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; D="$E/DotNetSdk"; out=Temp/WoodsSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
cp "$E/Managed/UnityEngine/UnityEngine.CoreModule.dll" $out/
W=Assets/Scripts/Night/Woods
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -langversion:latest -out:$out/sim.dll @$out/sim.rsp -r:$out/UnityEngine.CoreModule.dll AgentScripts/woods-sim/Sim.cs $W/WoodsRules.cs $W/WoodsState.cs $W/WoodsMap.cs $W/WoodsTimes.cs $W/WoodsChase.cs $W/WoodsPart.cs $W/WoodsSpitPlan.cs || exit 1
"$D/dotnet.exe" $out/sim.dll
