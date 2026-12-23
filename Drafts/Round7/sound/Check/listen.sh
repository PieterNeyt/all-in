#!/bin/bash
# Makes the clips of NightSound outside Unity and measures them next to those of the game: listen.sh <out folder>
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$here/../../../.."; out="$1"; mkdir -p "$out/run"
S="$root/Assets/Editor/Sounds"
sed 's/^    static float\[\] Pushed(/    public static float[] Pushed(/' "$S/ThingSound.cs" > "$out/ThingSound.cs"
cat > "$out/Listen.csproj" <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><RollForward>LatestMajor</RollForward><LangVersion>9.0</LangVersion><EnableDefaultItems>false</EnableDefaultItems></PropertyGroup><ItemGroup><Compile Include="$here/Stub.cs;$here/../Assets/Editor/Sounds/NightSound.cs;$S/SoundKit.cs;$S/Track.cs;$S/Instruments.cs;$S/TortureSound.cs;$S/Music.cs;ThingSound.cs" /></ItemGroup></Project>
X
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$out/Listen.csproj" -c Release -v q -o "$out/bin" 2>&1 | grep -E "error|Warn|Error" | sort -u | head -20
cd "$out/run" && "$D" "$out/bin/Listen.dll"
