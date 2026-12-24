# rooms-chairs: state
Done: 30 places (11 open), 6 hiding places, tipping and bumping with noise, chairs that turn behind your back, darker look, two sounds. Next: only what comes out of the first try in Unity.
## Files
- `Assets/Editor/Models/ChairPlaces.cs`: furniture, places, bare ways, which way a chair falls, the row of theatre seats.
- `Assets/Scripts/Night/LooseChairs.cs` (rules and picture) and `LooseChair.cs` (the click), `Assets/Editor/ChairSetup.cs` (puts them in the scene), `Assets/Editor/Sounds/ChairSound.cs`.
- `FIXES.md` is made: change `Check/edit.js` (ChairRoom.cs, ChairCrowd.cs) or `Check/more.md` (NightSetup.cs), then `node Check/edit.js; node Check/blocks.js`.
## Checks (all good)
- `Check/run.sh Chairs check count "name:x,y,z:x,y,z"`: 30 places against kind, size, solids, reach and sight, those below a chair with that chair tipped; pictures in `Check/Pictures`. `TIP=1` before it draws tipped chairs, `FAST=1` skips the build.
- `Check/walk.sh` after it: his ground, from door to door and to every hiding place.
## techniques.md
Used: instancing for the crowd with detail levels per distance, cones instead of round lamps, one mesh per thing with vertex colours. Left out: GPU Resident Drawer (a setting of the whole project).
