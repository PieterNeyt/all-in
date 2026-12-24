#!/bin/bash
# Recompiles the open Editor and reports compile errors.
cd "$(dirname "$0")/.."
unity command --project-path . script recompile > /dev/null; sleep 4
for i in $(seq 1 150); do r=$(timeout 20 unity command --project-path . script recompile_status 2>&1); echo "$r" | grep -qE 'status: (completed|up_to_date)' && break; sleep 2; done
echo "$r" | grep -E 'status|failed|errors'
