#!/bin/bash
# Is the dining hall always on the right, is there always one way to it, and does it open at midnight: sim.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/diningdoorsim"; mkdir -p "$out"
node "$here/apply.mjs" "$out/src" || exit 1
cat > "$out/Sim.csproj" <<E
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultItems>false</EnableDefaultItems></PropertyGroup><ItemGroup><Compile Include="$here/Sim/Sim.cs;src/Assets/Scripts/Ring.cs;src/Assets/Scripts/CastleRules.cs" /></ItemGroup></Project>
E
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$out/Sim.csproj" -c Release -v q -o "$out/bin" 2>&1 | grep error | sort -u; "$D" "$out/bin/Sim.dll"
