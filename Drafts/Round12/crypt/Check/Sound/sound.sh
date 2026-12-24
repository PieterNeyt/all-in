#!/bin/bash
# Makes the sounds of the crypt outside Unity in a copy, and measures them.
here="$(cd "$(dirname "$0")" && pwd -W)"; mine="$(cd "$here/../.." && pwd -W)"; root="$(cd "$mine/../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/crypt/sound"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out/run/Assets/Sounds"
"$net" build "$here/Sound.csproj" -nodeReuse:false -v q -p:Mine="$mine" -p:Root="$root" -p:Out="$out" 2>&1 | grep "error" | sort -u | cut -c1-250
cd "$out/run" && PATH="$PATH:/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/Managed/UnityEngine" "$net" "$out/bin/Sound.dll" "$@"
node -e 'const fs=require("fs"),path=require("path");const w=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(f=>f.isDirectory()?w(d+"/"+f.name):f.name.endsWith(".wav")?[d+"/"+f.name]:[]);for(const f of w(".")){const b=fs.readFileSync(f),r=b.readUInt32LE(24),ch=b.readUInt16LE(22),n=(b.length-44)/2/ch;let p=0,s=0,c=0,z=0,l=0;for(let i=0;i<n;i++){const v=b.readInt16LE(44+2*ch*i)/32768;p=Math.max(p,Math.abs(v));s+=v*v;if(Math.abs(v)>.999)c++;if(v*l<0)z++;l=v}console.log(path.basename(f),(n/r).toFixed(2)+" s","peak",p.toFixed(2),"rms",Math.sqrt(s/n).toFixed(3),"clipped",c,"about",Math.round(z*r/2/n)+" Hz","end",Math.abs(l).toFixed(4))}'
