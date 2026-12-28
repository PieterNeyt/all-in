#!/bin/bash
# Compiles the scripts of the game and of the editor without Unity, to find mistakes while another agent has the place. Needs one earlier compile by Unity.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"; B=Library/Bee/artifacts/1900b0aE.dag; out=Temp/Check; mkdir -p $out
one(){ grep -vE '^"?Assets/.*\.cs"?$|^-out|^-refout|^-analyzer|^/analyzer|^-additionalfile|^/additionalfile' $B/$1.rsp | sed "s#$B/Assembly-CSharp.ref.dll#$out/Assembly-CSharp.dll#" > $out/$1.rsp
  eval "$2" | sed 's/.*/"&"/' >> $out/$1.rsp; echo "-out:\"$out/$1.dll\"" >> $out/$1.rsp
  "$D/dotnet.exe" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig @$out/$1.rsp 2>&1 | grep -E "error" | sort -u | head -30; echo "$1 checked"; }
one Assembly-CSharp "find Assets -name '*.cs' -not -path '*/Editor/*'"
one Assembly-CSharp-Editor "find Assets -path '*/Editor/*' -name '*.cs'"
