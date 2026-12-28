#!/bin/bash
# Plays the gambling room a few million times with the real GambleRules, without Unity: the edge of the house per game and stake, and what a night of gambling does to a purse.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; D="$E/DotNetSdk"; out=Temp/GambleSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
{ echo "public static class EventRules {"; sed -n "/public static uint Mixed/,/^    }/p" Assets/Scripts/Night/EventRules.cs; echo "}"; } > $out/Mixed.cs
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -langversion:latest -out:$out/sim.dll @$out/sim.rsp AgentScripts/gamble-sim/*.cs $out/Mixed.cs Assets/Scripts/Night/GambleRules.cs || exit 1
"$D/dotnet.exe" $out/sim.dll
