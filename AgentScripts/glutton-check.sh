#!/bin/bash
# Whether the teeth of the Glutton in the open scene come through his lips, over one round.
cd "$(dirname "$0")/.."
unity command --project-path . script run --file AgentScripts/GluttonCheck.cs --entry GluttonCheck.Lips --args "[${1:-18}]" --timeout 300 2>&1 | cut -c1-300
