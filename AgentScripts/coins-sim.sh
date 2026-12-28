#!/bin/bash
# coins-sim.sh [games, 400]: the money of whole games for one to four players who play weak, average or good, without Unity. With the real castle, loot, tasks, events and prices.
# Guesses, not measured: how fast they search and what they find, in Coins.cs under Styles. How often he catches them comes from nights-sim.sh.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; D="$E/DotNetSdk"; out=Temp/CoinsSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
cp "$E/Managed/UnityEngine/UnityEngine.CoreModule.dll" $out/
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -nowarn:CS0649 -langversion:latest -out:$out/sim.dll @$out/sim.rsp -r:$out/UnityEngine.CoreModule.dll AgentScripts/coins-sim/*.cs Assets/Scripts/Trip/TripRules.cs $N/{ChoreRules,EventRules,AwayRules,Goods,LootSpawn,HousePlan,NightRing,NightRooms,NightCast,NightWeb,RoomSpot}.cs || exit 1
"$D/dotnet.exe" $out/sim.dll "${1:-400}"
