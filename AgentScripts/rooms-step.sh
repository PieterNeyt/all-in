#!/bin/bash
# Shared pieces, voices, the hall, and then rooms by name.
cd "$(dirname "$0")/.."
U="unity command --project-path ."
cat > AgentScripts/SharedMake.cs <<'C'
using System.Linq;
public static class SharedMake { public static string All() { (Model.ForFilm, Model.ForBake) = (false, false); return string.Join("\n", Shared.All().Select(p => Model.Report(p, 60000))); } }
C
$U script run --timeout 580 --file AgentScripts/SharedMake.cs --entry SharedMake.All </dev/null | grep -E "triangles|rror" | cut -c1-200
$U script eval --timeout 580 'return VoiceSound.Make();' </dev/null | head -c 400
$U script eval --timeout 570 'return await HallScene.Build();' </dev/null | head -c 600
for room in "$@"; do echo "=== $room"; bash AgentScripts/room.sh $room 2>&1 | cut -c1-300 | grep -vE "^ +ok|height 0,0|m2, "; done
echo "errors:"; $U console get --level error </dev/null | grep -oE '"message":"[^"]{0,260}' | sort | uniq -c | head
