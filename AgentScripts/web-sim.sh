#!/bin/bash
# Deals thousands of nights with the real NightWeb and the real sizes of the rooms, without Unity: web-sim.sh [games] [nights]
# The sizes are in web-sim/rooms.txt. Again after the rooms or the hall changed: Night scene open, then unity command --project-path . script run --file AgentScripts/RoomSizes.cs --entry RoomSizes.Write
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; D="$E/DotNetSdk"; M="$E/Managed/UnityEngine/UnityEngine.CoreModule.dll"; out=Temp/WebSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
cp "$M" $out/
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -nowarn:CS0649 -langversion:latest -out:$out/sim.dll @$out/sim.rsp -r:$out/UnityEngine.CoreModule.dll AgentScripts/web-sim/*.cs $N/HousePlan.cs $N/NightRing.cs $N/NightRooms.cs $N/NightCast.cs $N/NightWeb.cs $N/RoomSpot.cs $N/DuctRules.cs $N/ChoreRules.cs $N/Goods.cs Assets/Scripts/Trip/TripRules.cs || exit 1
"$D/dotnet.exe" $out/sim.dll AgentScripts/web-sim/rooms.txt "${1:-200}" "${2:-10}"
