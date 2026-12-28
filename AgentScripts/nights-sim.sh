#!/bin/bash
# nights-sim.sh [seconds in a night, 540] [number of the night, 5] [seconds that he stays away at the start]. Plays 240 whole nights of HunterRules in made-up rooms, without Unity, in a few seconds. Tells where he stood still for more than 8 s and who was caught in which minute, how long he was within 12 m of somebody on a hook while he hunted nobody, and whether he ever was in the witch room.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"; out=Temp/NightsSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -nowarn:CS0649 -langversion:latest -out:$out/sim.dll @$out/sim.rsp AgentScripts/nights-sim/*.cs Assets/Scripts/NpcGround.cs $N/HunterRules.cs $N/HunterTravel.cs $N/HunterSight.cs $N/NightRing.cs $N/NightRooms.cs $N/NightCast.cs AgentScripts/web-sim/Coming.cs $N/NightWeb.cs $N/HookRules.cs $N/RoomSpot.cs || exit 1
"$D/dotnet.exe" $out/sim.dll "${1:-540}" "${2:-5}" $3
