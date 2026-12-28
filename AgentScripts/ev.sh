#!/bin/bash
# ev.sh "code": runs one line in the open Editor and gives what it says.
cd "$(dirname "$0")/.."; unity command --project-path . script eval --timeout 900 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)" | cut -c1-700 | head -${2:-20}
