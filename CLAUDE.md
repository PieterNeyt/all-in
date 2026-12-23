# All In (working title)

Multiplayer horror escape game in a giant castle rented as a holiday home, 2 to 4 players, proximity voice chat, you gamble your own body parts. Unity 6000.7, URP.

## Before building any part
1. Read `Plan/PLAN.md` and `Plan/KAMERS.md` (the game and the rooms, written by the user, leading), then `GAME.md` for what exists and `script.md` for the film.
2. Look up online whether there are techniques to make the part look better or run lighter, and add what is useful to `techniques.md`.
3. Read the chapters of `techniques.md` that belong to the part, and use them. Say which ones were used and which were left out, and why. Mark what is done with **[in]**.

## Rules
- One thing at a time, rough first, then ask for comments. One question at a time.
- Work live in the open editor. No builds, no packages, no copies of versions: files are overwritten.
- All models are our own, made in `Assets/Editor/Models`, shown in `Assets/Scenes/Lineup.unity`. Simple shapes, flat colours.
- Game text in English. No AI voices; screams and horror sounds are fine.
- Simple C#, no namespaces, few comments.

## Commands
- `bash AgentScripts/go.sh` compiles, `bash AgentScripts/models.sh Friends Rest` makes the models again and takes pictures in `Temp/Shots`.
- The opening is a recorded film. `bash AgentScripts/opening.sh` makes its models (files that end in ` film`, only for the film), sound and scene; `opening.sh "castle"` only one group. When and what: `Assets/Scripts/Plan.cs`.
- `bash AgentScripts/film.sh` records the opening from the open Arrival scene to `Temp/opening.mp4` (below 20 MB). Every shot is a file in `Film/`: `film.sh 3 7` makes only those again, `film.sh all` everything. `Film.Sheet` in `Film.cs` gives a sheet of moments. `Steady.Measure` checks all motion, `Close.Take` one face from close by. Run both before saying that something moves well.
