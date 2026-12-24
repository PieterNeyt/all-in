#!/bin/bash
# Measures steps, sound and view outside Unity with the real Gait, OwnBody, Footfalls, Stride and HandLag of this moment.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; friends="$here/../../friends/Check"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/walk3"; copy="$out/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$copy/mine"
cp -r "$root/Assets/Scripts" "$copy/Assets/"; cp -r "$root/Assets/Editor/Models" "$root/Assets/Editor/Trailer" "$copy/Assets/Editor/"
[ -n "$WITH" ] && { (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../../$WITH/FIXES.md" really) || exit 1; cp -r "$here/../../$WITH/Assets/." "$copy/Assets/"; }
cp -r "$here/../Assets/." "$copy/Assets/"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
[ -n "$TRY" ] && sed -i -E "$TRY" "$copy/Assets/Scripts/Gait.cs"
cp "$friends"/{Stub,Draw,Main,Way,Clip,Motion}.cs "$copy/mine/"; cp "$here/Feet.cs" "$copy/mine/Motion2.cs"
node -e '
const fs=require("fs"),d=process.argv[1]+"/";let m=fs.readFileSync(d+"Main.cs","utf8");
m=m.replace("public void Nudge(Vector3 v) { }","public void Nudge(Vector3 v) { } public bool IsTied; public static Action<Player,int> OnLanded; public void Landed(int f) => OnLanded?.Invoke(this,f);");
m=m.replace("        string to = a[0];","        string to = a[0];\n        if (a[1] == \"feet\") { Feet(); return; }");
m+="\npublic class EggLook : MonoBehaviour { public GameObject Whole, Pieces; }\npublic class MaskLook : MonoBehaviour { public Transform Face; }\npublic class Setting { public bool IsOn; }\npublic static class Settings { public static Setting CalmCamera = new Setting(); }\npublic class Hunter { public static Hunter Now; public bool Drags(int b) => false; }\n";
fs.writeFileSync(d+"Main.cs",m)' "$copy/mine"
sed -i "s/class MonoBehaviour : Component { }/class MonoBehaviour : Component { public bool enabled = true; }/" "$copy/mine/Stub.cs"
sed 's#$(S)/OwnBody.cs;#$(S)/OwnBody.cs;$(S)/Footfalls.cs;$(S)/Stride.cs;$(S)/Night/HandLag.cs;#; s#$(Mine)/Motion.cs#$(Mine)/Motion.cs;$(Mine)/Motion2.cs#' "$friends/Draw.csproj" > "$copy/mine/Draw.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Draw.dll"
"$net" build "$copy/mine/Draw.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" -p:Mine="$copy/mine" -p:Fix=1 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Draw.dll" ] && "$net" "$out/bin/Draw.dll" "$out" feet
