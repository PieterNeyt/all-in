#!/bin/bash
# Makes the sounds with the real code, outside Unity, into Listen/. bash Check/Sound/sound.sh all | "Fear knock"
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../../.." && pwd -W)"; mine="$here/../.."
out="$(cygpath -m "${TEMP:-/tmp}")/dreadsound"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
mkdir -p "$out/copy" "$out/run/Assets/Sounds"; cp "$mine/Assets/Editor/Sounds/FearSound.cs" "$out/copy/"
sed 's/    static float\[\] Laugh(/    public static float[] Laugh(/' "$root/Assets/Editor/Sounds/VillainSound.cs" > "$out/copy/VillainSound.cs"
{ sed -n "1,33p" "$root/Assets/Scripts/Plan.cs"; echo "public static class Plan {"; sed -n "/const string Vowels/,/^    }$/p" "$root/Assets/Scripts/Plan.cs" | sed "/^    static readonly float/,\$d"; sed -n "/public static List<Syllable> Syllables/,/^    }$/p" "$root/Assets/Scripts/Plan.cs"; echo "}"; } > "$out/copy/Plan.cs"
"$dotnet" build "$here/Sound.csproj" -c Release -v q -nodeReuse:false -p:Root="$root" -p:Copy="$out/copy" -p:Out="$out" 2>&1 | grep -E "error|rror\(s\)" | sort -u | head
(cd "$out/run" && "$dotnet" "$out/bin/Sound.dll" "$@") && mkdir -p "$mine/Listen" && cp "$out/run/Assets/Sounds/"*.wav "$mine/Listen/"
