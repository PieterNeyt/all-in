#!/bin/bash
# Puts FIXES.md into a copy of the shader, compiles it for real with the compiler and the files of Unity, and counts. Run: bash Check/cost.sh
source "$(dirname "$0")/tools.sh"
copy="$out/shader"; rm -rf "$copy"; mkdir -p "$copy/Assets/Shaders"; cp "$root/Assets/Shaders/"* "$copy/Assets/Shaders/"; cp "$mine/Assets/Shaders/"* "$copy/Assets/Shaders/"
awk '/^# Assets\/Shaders/{on=1} /^# Assets\/(Scripts|Editor)/{on=0} on' "$mine/FIXES.md" > "$out/shader.md"
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$out/shader.md" really)
night="_ADDITIONAL_LIGHTS,_ADDITIONAL_LIGHT_SHADOWS,_REFLECTION_PROBE_BLENDING,_REFLECTION_PROBE_BOX_PROJECTION,_REFLECTION_PROBE_ATLAS,_SCREEN_SPACE_OCCLUSION,_CLUSTER_LIGHT_LOOP,PROBE_VOLUMES_L1"
node "$here/extract.mjs" "$root/Assets/Shaders/Clay.shader" ForwardLit "$out/old.hlsl"; node "$here/extract.mjs" "$copy/Assets/Shaders/Clay.shader" ForwardLit "$out/new.hlsl"
count() { warp compile "$1" Fragment ps_5_0 "$unity,$2" "$out/$3.asm" "${packages[@]}" 2>&1 | cut -c1-220; }
echo "== The whole shader, every road in it"
for soft in LOW MEDIUM HIGH; do echo "$soft before        $(count "$out/old.hlsl" "$night,_SHADOWS_SOFT_$soft" old)"; echo "$soft inside        $(count "$out/new.hlsl" "$night,_SHADOWS_SOFT_$soft,_INDOORS" new)"; done
echo "HIGH outside after  $(count "$out/new.hlsl" "$night,_SHADOWS_SOFT_HIGH" outside)"
[ "$1" = short ] && exit
echo "== One pattern at a time: the shader with that pattern filled in, less the shader with no pattern at all"
only() { sed -E "s/int pattern = \(int\)round\(input.second.w\);/int pattern = $2;/; s/^#define REACH .*/#define REACH $3/; $4" "$1" > "$out/only.hlsl"; count "$out/only.hlsl" "$night,_SHADOWS_SOFT_HIGH$5" only; }
empty=99
echo "nothing before: $(only "$out/old.hlsl" $empty 7)"
echo "nothing inside: $(sed -E 's/^( *)Draw\(look, pattern.*$/\1/' "$out/new.hlsl" > "$out/none.hlsl"; count "$out/none.hlsl" "$night,_SHADOWS_SOFT_HIGH,_INDOORS" none)"
sed -i "s#\"[^\"]*Indoors.hlsl\"#\"$out/indoors only.hlsl\"#" "$out/new.hlsl"
for p in 0 1 3 4 5 6 7 8 9:8 10:0 11:1 12:0 13:0; do
  new=${p%:*}; old=${p#*:}
  cp "$copy/Assets/Shaders/Indoors.hlsl" "$out/indoors only.hlsl"; near="$(only "$out/new.hlsl" $new 7 "" ",_INDOORS")"
  sed -i -E 's/^    at.near = .*/    at.near = 0.0;/' "$out/indoors only.hlsl"; far="$(only "$out/new.hlsl" $new 7 "" ",_INDOORS")"
  sed -i -E 's/^    float small = .*/    float small = 1.0;/' "$out/indoors only.hlsl"; small="$(only "$out/new.hlsl" $new 7 "" ",_INDOORS")"
  echo "pattern $new | before: $(only "$out/old.hlsl" $old 7) | near: $near | far, or on Low: $far | small: $small"
done
