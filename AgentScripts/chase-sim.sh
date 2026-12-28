#!/bin/bash
# Plays last chases of LordRules and RoadPieces for one to four players on made-up roads, without Unity: how many they win, in how many somebody dies, how often he throws somebody and how many different things happen. Skill 0.5 is a group that plays well enough for the first time, 0.1 a careless one, 1.0 a good one. chase-sim.sh 1000 plays that many of each. chase-sim.sh 5 2 tells one of them, seed 5 with 2 players.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"; out=Temp/ChaseSim; mkdir -p $out
for f in "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll; do echo "-r:\"$f\""; done > $out/sim.rsp
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > $out/sim.runtimeconfig.json
N=Assets/Scripts/Night
"$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -o+ -nowarn:CS0649 -langversion:latest -out:$out/sim.dll @$out/sim.rsp AgentScripts/chase-sim/*.cs AgentScripts/nights-sim/Math.cs Assets/Scripts/NpcGround.cs $N/HunterRules.cs $N/HunterTravel.cs $N/LordRules.cs $N/LordTricks.cs $N/RoadPieces.cs $N/LordWay.cs $N/RoomSpot.cs $N/NightRing.cs $N/NightRooms.cs || exit 1
"$D/dotnet.exe" $out/sim.dll "$@"
