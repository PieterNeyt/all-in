# Fresh copies of the game, all changes again, FIXES.md again.
cp ../../../../Assets/Scripts/{LibraryGame,GalleryGame,ClockGame,LiftRug}.cs Assets/Scripts/; cp ../../../../Assets/Editor/{RoomPuzzleSetup,CastleSetup}.cs Assets/Editor/
for f in clock fixclock gallery fixgallery library setup late; do [ -f $f.mjs ] && node $f.mjs; done
cp Assets/Scripts/{LibraryRules,GalleryRules,ClockRules}.cs ../Assets/Scripts/
node blocks.mjs Assets/Scripts/LibraryGame.cs Assets/Scripts/GalleryGame.cs Assets/Scripts/ClockGame.cs Assets/Scripts/LiftRug.cs Assets/Editor/RoomPuzzleSetup.cs Assets/Editor/CastleSetup.cs 2>/dev/null
