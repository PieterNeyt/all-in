#!/bin/bash
# replay.sh old|new mono|net [every] [threads]: the tape again with one of both versions, in the Mono of Unity or in .NET. Were both done? Then it compares.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/fastslim"; u="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; net="$u/DotNetSdk/dotnet.exe"; every="${3:-1}"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
lib="$u/MonoBleedingEdge/lib/mono/unityjit-win32"; dir="$out/$1$2"; mkdir -p "$dir" "$out/host"
csc() { "$net" "$(ls "$u"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll)" -nologo -nostdlib -noconfig -optimize+ -langversion:9.0 -nowarn:1701,1702 "$@" || exit 1; }
core=(); for f in "$u"/DotNetSdk/shared/Microsoft.NETCore.App/*/{System*,mscorlib,netstandard}.dll; do case "$f" in *Native*) ;; *) core+=("-r:$f");; esac; done
run='{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}'
[ "$1" = old ] && slim="$out/OldSlim.cs" || slim="$here/../Assets/Editor/Models/Slim.cs $here/../Assets/Editor/Models/SlimRing.cs"
cp "$u"/Managed/UnityEngine/UnityEngine.{Core,Scripting,ManagedKernel}Module.dll "$u/Managed/UnityEngine/Unity.Scripting.dll" "$dir/"
all=("-r:$dir/UnityEngine.CoreModule.dll" "-r:$dir/UnityEngine.ManagedKernelModule.dll" "$here/Replay.cs" $slim)
if [ "$2" = mono ]; then
  [ -f "$out/host/Host.dll" ] || { csc "${core[@]}" "-out:$out/host/Host.dll" "$here/Host.cs"; echo "$run" > "$out/host/Host.runtimeconfig.json"; }
  csc "-r:$lib/mscorlib.dll" "-r:$lib/System.dll" "-r:$lib/System.Core.dll" "-r:$lib/Facades/netstandard.dll" "-out:$dir/Replay.exe" "${all[@]}"
  MONO_PATH="$lib;$lib/Facades" "$net" "$out/host/Host.dll" "$u/MonoBleedingEdge" $MONO "$dir/Replay.exe" "$out/tape.bin" "$dir/answers$every.bin" "$every" "${4:-1}"
else
  csc "${core[@]}" "-out:$dir/Replay.dll" "${all[@]}"; echo "$run" > "$dir/Replay.runtimeconfig.json"
  "$net" "$dir/Replay.dll" "$out/tape.bin" "$dir/answers$every.bin" "$every" "${4:-1}"
fi
[ "$1" = new ] && for k in mono net; do o="$out/old$k/answers$every.bin"; [ -f "$o" ] && { cmp "$o" "$dir/answers$every.bin" && echo "the same as old in $k ($(stat -c %s "$o") bytes)"; }; done
true
