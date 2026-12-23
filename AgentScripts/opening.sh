#!/bin/bash
# Makes everything of the opening again: film models, also those of the hall, the photo of Gerald, the sound and the scene.
# opening.sh "castle"    only one group of models
[ -f Temp/skipfilm ] && echo "skipped" && exit 0
set -e
cd "$(dirname "$0")/.."
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
U="unity command --project-path ."
Must(){ local out; out=$("$@" < /dev/null 2>&1) || { echo "$out" >&2; exit 1; }; if grep -qE "error CS|Exception" <<< "$out"; then echo "$out" >&2; exit 1; fi; echo "$out" | grep -vE "^(status|diagnostics|compileMs|executeMs|assemblyName|entry)" || true; }
R(){ Must $U script run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" ${3:+--args "$3"}; }
for g in ${1:-cast case host van reviewer yard nature road castle land}; do R Outside Models "[\"$g\"]"; done
if [ -z "$1" ]; then
    R Interior Furniture
    Must $U script eval --timeout 580 'Model.ForFilm = true; try { return Hall.Build().name; } finally { Model.ForFilm = false; }'
fi
R Outside Scene
R Table Portrait
R Shot Take '["portrait",0.25,52.02,-35.75,0.42,51.93,-34,34]'
R Table Clear
"$F" -y -loglevel error -i Temp/Shots/portrait.png -vf "crop=900:900,scale=256:256" "Assets/Models/Review photo.png"
Must $U script eval 'UnityEditor.AssetDatabase.Refresh(); return 1;' > /dev/null
R Outside Sound
R Outside Scene
