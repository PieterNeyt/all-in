#!/bin/bash
# Compiles all scripts with these copies instead of the originals, then runs the tests. bash Drafts/Round2/hands/Check/gen.sh
cd "$(dirname "$0")"; here="$(pwd -W)"; root="$(cd ../../../.. && pwd -W)"; unity="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; dotnet="$unity/DotNetSdk/dotnet.exe"
out="$(cygpath -m "${TEMP:-/tmp}")/handscheck"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
list() { # folder
  (cd "$root/Assets/$1" && find . -name '*.cs' | sed 's#^\./##') | while read f; do
    if [ -f "../Assets/$1/$f" ]; then echo "$here/../Assets/$1/$f"; else echo "$root/Assets/$1/$f"; fi; done
  (cd "../Assets/$1" && find . -name '*.cs' | sed 's#^\./##') | while read f; do [ -f "$root/Assets/$1/$f" ] || echo "$here/../Assets/$1/$f"; done; }
project() { # name folder extra
  { echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems><AllowUnsafeBlocks>true</AllowUnsafeBlocks><DefineConstants>UNITY_EDITOR;UNITY_6000;UNITY_6000_7_OR_NEWER;ENABLE_INPUT_SYSTEM;UNITY_STANDALONE_WIN;UNITY_STANDALONE</DefineConstants><NoWarn>CS0649;CS0436;CS8632;CS0618;CS0169;CS0414;MSB3277;CS1701;CS1702</NoWarn><AssemblyName>'$1'</AssemblyName></PropertyGroup><ItemGroup>'
    list "$2" | sed 's#.*#<Compile Include="&" />#'
    echo "<Reference Include=\"$unity/Managed/UnityEngine/*.dll\" /><Reference Include=\"$root/Library/ScriptAssemblies/*.dll\" Exclude=\"$root/Library/ScriptAssemblies/Assembly-CSharp*.dll\" />$3</ItemGroup></Project>"; } > "$out/$1.csproj"
  "$dotnet" build "$out/$1.csproj" -v q -p:BaseIntermediateOutputPath="$out/obj$1/" -p:OutputPath="$out/bin$1/" 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -40; }
project Game Scripts ""
project Edit Editor "<Reference Include=\"$out/binGame/Game.dll\" />"
"$dotnet" build "$here/Sim/HandsSim.csproj" -v q -p:BaseIntermediateOutputPath="$out/objSim/" -p:OutputPath="$out/binSim/" 2>&1 | grep -E "error" | sort -u
"$dotnet" "$out/binSim/HandsSim.dll" "$@"
