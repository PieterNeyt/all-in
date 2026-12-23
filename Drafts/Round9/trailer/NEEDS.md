# Trailer: from here to the film

Only new files, no blocks for existing ones. Nothing goes into the build: all code is in `Assets/Editor`. The scenes are opened as an empty stage in memory and never saved; while a stage is open, `TrailerGuard` also refuses to save any scene.

## Commands, in the folder of the project

1. Put it in:
   `cp -r Drafts/Round9/trailer/Assets/Editor/Trailer Assets/Editor/`
   `cp Drafts/Round9/trailer/AgentScripts/Trailer.cs AgentScripts/`
   `cp -r Drafts/Round9/trailer/AgentScripts/trailer AgentScripts/`
   Let Unity compile, console without errors. Save the open scene.
2. Look first: `bash AgentScripts/trailer/trailer.sh sheet`
   Gives `Film/Trailer/sheet.png`: every shot at the start, the middle and the end. It is also the check: a missing room, door, port, seat or person stops it with the name of the shot. After a change in `plan.mjs` ask it again.
3. Record: `bash AgentScripts/trailer/trailer.sh record`
   2560x1440 at 60, drawn at 3840x2160. Every shot is a file in `Film/Trailer/2560x1440`; after a stop the same command goes on. One shot again: `trailer.sh record 36`.
4. Cards, words, sound and film, without the Editor: `bash AgentScripts/trailer/trailer.sh film`
   Gives `C:\Users\neytp\Videos\All In trailer.mp4` and `All In trailer thumbnail.png`.

3 and 4 in one: `trailer.sh all`. Other sizes: `SIZE=1920x1080 FINER=2` or `SIZE=3840x2160 FINER=1.5` in front of it.

If something stops halfway, the script leaves Play Mode and opens Castle again. By hand: `unity command --project-path . script run --file AgentScripts/Trailer.cs --entry Trailer.Close --args "[]"`.

## How long

At the measured 7 frames a second the 3720 frames of Unity take about 9 minutes, and the 43 frames of running up before each shot are not drawn. Starting Play Mode three times comes on top. How long the cards and the encoding take at 1440p is not measured.

## What to look at on the sheet

- 04 and 05 are moments of the opening film (43.05 s and 46.65 s): if its times changed, change `filmAt` in `plan.mjs`.
- 09, 33: the chain between the two wrists. 37: his face just before the lens, not through it. 28, 39, 40: how they sit. 42: his face in the crack of the door.
- 36: dark, but not black. `lamps` is the share of the lamps of the room, `lights` are the extra ones.

## Where what is

`plan.mjs` holds every time, place, word and noise. `SHOTLIST.md` is written from it (`node AgentScripts/trailer/shotlist.mjs SHOTLIST.md`). `cards.html` draws the cards, `TrailerSound.cs` is the music, `stage.mjs <folder>` draws the staging without Unity.
