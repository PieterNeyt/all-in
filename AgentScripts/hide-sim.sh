#!/bin/bash
# Chases somebody round a corner in made-up rooms, without Unity: out of sight for 1 to 2 s, then into a hiding place. Tells how often he opens that one, and how often he went straight to it.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"; out=Temp/HideSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -nowarn:CS0649 -langversion:latest -out:$out/sim.dll @$out/sim.rsp -main:Hides AgentScripts/hide-sim/*.cs AgentScripts/TryHide.cs AgentScripts/nights-sim/*.cs Assets/Scripts/NpcGround.cs $N/HunterRules.cs $N/HunterTravel.cs $N/HunterSight.cs $N/NightRing.cs $N/NightRooms.cs $N/NightCast.cs AgentScripts/web-sim/Coming.cs $N/NightWeb.cs $N/HookRules.cs $N/RoomSpot.cs || exit 1
"$D/dotnet.exe" $out/sim.dll "$@"
