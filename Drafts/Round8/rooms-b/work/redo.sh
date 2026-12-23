#!/bin/bash
# Makes ../FIXES.md and ../Assets again from the present Assets. BAD: that change has to be looked at. Only before the blocks are in.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$here/../../../.."; temp="$(cygpath -m "${TEMP:-/tmp}")/roomsbredo"
rm -rf "$temp"; mkdir -p "$temp/old/Assets"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$temp/old/Assets/"
cd "$temp/old" && find . -name "*.meta" -delete && find . -name "*.cs" -print0 | xargs -0 sed -i 's/\r$//'
cp -r "$temp/old" "$temp/new"; cd "$temp/new" && node "$here/e1.mjs" && node "$here/e2.mjs"
cd "$temp" && node "$here/../Check/blocks.mjs" old new Assets/Scripts/{BathRules,BathGame,ChairRules,ChairCrowd,ChairGame,ArchedGame,BentGame,NookRoom,Moving}.cs Assets/Editor/{CastleSetup,RoomPuzzleSetup}.cs Assets/Editor/Models/BathHouse.cs > "$here/../FIXES.md" 2>errors.txt; grep -v warning errors.txt
cp new/Assets/Scripts/{Remark,ShrinkingShoes}.cs "$here/../Assets/Scripts/"; cp new/Assets/Editor/BathProps.cs "$here/../Assets/Editor/"
cd "$root" && node AgentScripts/fixes.js Drafts/Round8/rooms-b/FIXES.md
