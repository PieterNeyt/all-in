# Sourced by the other scripts: where everything is, and how to call the compiler.
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; mine="$root/Drafts/Round10/surface"
out="${OUT:-$(cygpath -m "${TEMP:-/tmp}")/surface}"; mkdir -p "$out"
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
[ -f "$out/warp/warp.dll" ] && [ "$out/warp/warp.dll" -nt "$here/warp/Program.cs" ] || "$dotnet" build "$here/warp/warp.csproj" -nodeReuse:false -v q -o "$out/warp" -p:BaseIntermediateOutputPath="$out/obj/" | grep -E "error" 
cache="$root/Library/PackageCache"
packages=("Packages/com.unity.render-pipelines.universal-config/>$(ls -d "$cache"/com.unity.render-pipelines.universal-config@*)/" "Packages/com.unity.render-pipelines.universal/>$(ls -d "$cache"/com.unity.render-pipelines.universal@*)/" "Packages/com.unity.render-pipelines.core/>$(ls -d "$cache"/com.unity.render-pipelines.core@*)/")
warp() { MSYS2_ARG_CONV_EXCL='*' "$dotnet" "$out/warp/warp.dll" "$@"; }
# What Unity defines for Direct3D 11.
unity="SHADER_API_D3D11,SHADER_API_DESKTOP,SHADER_TARGET=45,UNITY_VERSION=60007010,SHADER_STAGE_FRAGMENT,INSTANCING_ON"
