# The film: what to run, in this order, from the project folder
Editor open, not in Play Mode, nobody working in it.

1. `cp -r Drafts/Round6/film/Assets Drafts/Round6/film/AgentScripts .`
   (Walker, Unpacking, Plan, Arrival, Castle, People, OpeningSound, Film.cs, film.sh)
2. `bash AgentScripts/go.sh`
3. `bash AgentScripts/opening.sh` : all film models, the hall, sound and scene. Needed: the film models and the sound on disk are older than the code.
4. Look before recording (door shut, a crack, open, shutting; every case):
   `unity command --project-path . script run --file AgentScripts/Film.cs --entry Film.Sheet --args '["film","28 36 44 53.6 54.6 55.8 57 58.5 60 62 65 67.4 67.9 68.1"]'` -> `Temp/Shots/film.png`
   `unity command --project-path . script run --file AgentScripts/Steady.cs --entry Steady.Measure`
5. `bash AgentScripts/film.sh` : records every shot that has no file in `Film/60` (now all of them), then encodes, checks and puts it in `Assets/Film/Opening.mp4`. Stopped halfway: the same command goes on.
   After a correction: `bash AgentScripts/film.sh 12 13` for only those shots.
6. The menu, the way out and the way home use the same castle. Make those scenes again: `unity command --project-path . script eval --timeout 580 "return MenuScene.Build();"`, the same with `EscapeSetup.Build()` and `HomeSetup.Build()`.
7. Build. Start.unity does not have to be made again, it follows the file of the clip.

# Lines in files of others
CLAUDE.md, the line about film.sh: "records the opening (1080p, 60 frames) and puts it in the game when it is complete; `Temp/opening.mp4` (below 20 MB) is for sharing. Every shot is a file in `Film/60/`: `film.sh 3 7` makes only those again, `film.sh all` also the models, the sound and the scene."

`Walker.Hold` has one value left (Side). `Find` still asks for it because five setups pass it; it can go when those are free.
