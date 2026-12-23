#!/bin/bash
# After check.sh: the messages of the compiled game, and host and guest with a delay between them.
here=$(cygpath -m "$(cd "$(dirname "$0")" && pwd)"); root=$(cygpath -m "$here/../../../.."); out=$(cygpath -m "$TEMP")/guestcheck
data="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"
export DOTNET_CLI_HOME=$out/home DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$data/DotNetSdk/dotnet.exe" build "$here/Sim/Sim.csproj" -nodeReuse:false -v q "-p:Out=$out" "-p:Editor=$data" | grep "error" | sort -u
"$data/DotNetSdk/dotnet.exe" "$out/Sim/bin/Sim.dll" "$data/Managed/UnityEngine" "$data/Managed" "$root/Library/ScriptAssemblies" "$out/Game/bin/netstandard2.1"
