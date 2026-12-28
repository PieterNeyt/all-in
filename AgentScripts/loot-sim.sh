#!/bin/bash
# loot-sim.sh [nights, 500]: how many pieces of loot lie in every room, without Unity. With the real castle, rules and places; loot-sim/places.txt was read out of the room prefabs, as number:size:shut.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; D="$E/DotNetSdk"; out=Temp/LootSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
cp "$E/Managed/UnityEngine/UnityEngine.CoreModule.dll" $out/
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -nowarn:CS0649 -langversion:latest -out:$out/sim.dll @$out/sim.rsp -r:$out/UnityEngine.CoreModule.dll AgentScripts/loot-sim/*.cs $N/{EventRules,Goods,LootSpawn,HousePlan,NightRing,NightRooms,NightCast,NightWeb,RoomSpot}.cs Assets/Scripts/Trip/TripRules.cs || exit 1
"$D/dotnet.exe" $out/sim.dll "${1:-500}"
