#!/bin/bash
# The makers with the blocks of this folder outside Unity: make.sh count <folder of export.mjs> | draw <folder> <makers,...> <model[:turn[:up[:height[:size]]]]> ...
# FAST=1 leaves the pictures of the present models as they are.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/slimcheck"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
go() {
  kind="$1" extra="$2"; shift 2
  bash "$here/check.sh" $kind > "$out/$kind.txt" || { cat "$out/$kind.txt"; exit 1; }
  rm -f "$out/make$kind/bin/Make.dll"
  "$net" build "$here/Make/Make.csproj" -nodeReuse:false -v q -p:Copy="$out/copy$kind" -p:Out="$out/make$kind" $extra 2>&1 | grep -E "error" | sort -u | cut -c1-260
  mkdir -p "$out/run"; cd "$out/run"; "$net" "$out/make$kind/bin/Make.dll" "$@"
}
[ "$1" = draw ] && [ -z "$FAST" ] && go old -p:DefineConstants=OLD "$@" | grep -v "^drawn"
go new "" "$@" | grep -v "^drawn"
