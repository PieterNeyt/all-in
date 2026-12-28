#!/bin/bash
# Makes the cleaning lady again: models, prefab and sounds. maid.sh [models|sounds]
cd "$(dirname "$0")/.."
E(){ unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-700; }
[ "$1" = sounds ] || E 'string said = MaidThings.All(); MaidMake.Build(); UnityEditor.AssetDatabase.SaveAssets(); return said;'
[ "$1" = models ] || E 'return MaidSound.Make("all");'
