# Needs in files of others

## 1. Castle.cs and CastleDress.cs (hall agent did not copy them)
Whole files are in `Patched/Assets/Editor/Models/`, made from the originals of 23 Dec 20:45 and compiled. Copy them, or by hand:

Castle.cs, `Build`
- old `null, V(side * 1.9f, 3f, -13.2f), Door(side)`
- new `null, V(side * 2.02f, 3f, -13.66f), Door(side)`

Castle.cs, `Keep` (its top lay at the same height as the top step in front of the hall)
- old `V(0f, 3f, 0f), H(13.6f, 10.6f));`
- new `V(0f, 3f, 0f), H(13.6f, 10.4f));`

Castle.cs, `Entrance` (the stone beside the doors lay in the same plane as the arch of the hall)
- old `H(1.3f, 1.45f), V(side * 3.3f, 13f, -11.75f), H(1.1f, 1.25f)`
- new `H(1.28f, 1.45f), V(side * 3.3f, 13f, -11.75f), H(1.08f, 1.25f)`

Castle.cs, `Door`: planks, bands and knob, see the patched file.

CastleDress.cs, `Welcome`, before `foreach (float side in Sides)`
- new `            // None where the doors swing.` and `            if (i > 9) continue;`

## 2. Assets/Scripts/Ending/EscapeShow.cs, together with 1
The hinges moved outwards; at 100 degrees the leaves would stand in the wall.
- old `DoorOpen = 100f`
- new `DoorOpen = 88f`

## 3. CLAUDE.md, the line about film.sh
- old ``records the opening from the open Arrival scene to `Temp/opening.mp4` (below 20 MB). Every shot is a file in `Film/`: `film.sh 3 7` makes only those again, `film.sh all` everything.``
- new ``records the opening (1080p, 60 frames) and puts it in the game when it is complete; `Temp/opening.mp4` (below 20 MB) is for sharing. Every shot is a file in `Film/60/`: `film.sh 3 7` makes only those again, `film.sh all` also the models, the sound and the scene.``
