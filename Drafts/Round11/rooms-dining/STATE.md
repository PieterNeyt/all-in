# rooms-dining: state
Done: 30 places and 6 hiding places, tipping chairs, falling cutlery, look, sound of the air. Compiles with all parts.
Next: only what comes out of the first try in Unity.
## Files
- `Assets/Editor/Models/DiningHallNight.cs`: places, furniture, new models, dirt (second half of the class DiningHall).
- `Assets/Scripts/Night/DiningNight.cs`, `TippedChair.cs`, `Assets/Editor/DiningNightSetup.cs`.
- `Check/edit.js`: every change to the old files. Then `Check/run.sh DiningHall count check "name:x,y,z:x,y,z[:fov:brightness]"`, `Check/walk.sh`. `OPEN=1` opens all lids and tips three chairs.
- `Pictures/after.png` (as it is lit), `close.png` (five times brighter, open), `above-dining-hall.png` (all places).
## techniques.md
Used: vertex colours for dirt (no textures), few shadow lamps, bounced light of the room, flat stains. Not used: detail levels, they belong to the part triangles.
