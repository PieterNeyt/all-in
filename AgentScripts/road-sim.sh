#!/bin/bash
# road-sim.sh [seeds]: deals the road of the last day that many times with the real sizes and doorways (web-sim/rooms.txt), without Unity. How long it is, whether anything ever stands in anything, and how long it takes.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; D="$E/DotNetSdk"; out=Temp/RoadSim; mkdir -p $out
M="$E/Managed/UnityEngine/UnityEngine.CoreModule.dll"
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp; echo "-r:\"$M\"" >> $out/sim.rsp; cp "$M" $out/
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -langversion:latest -out:$out/sim.dll @$out/sim.rsp AgentScripts/road-sim/Sim.cs $N/NightRoad.cs $N/NightRing.cs $N/NightRooms.cs $N/NightCast.cs $N/NightWeb.cs $N/HousePlan.cs $N/RoomSpot.cs || exit 1
"$D/dotnet.exe" $out/sim.dll "${1:-5000}"
