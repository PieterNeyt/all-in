# Putting the new trailer in (45.0 s, 27 shots, 5 of them cards or black)

Run from `C:/Users/neytp/UnityProjects/Hotel` in Git Bash, Unity free, open scene saved. In this order:

```
cp -r Drafts/Round11/trailer-music/Assets/. Assets/
cp -r Drafts/Round11/trailer-music/AgentScripts/. AgentScripts/
cp -r Drafts/Round11/trailer/Assets/. Assets/
cp -r Drafts/Round11/trailer/AgentScripts/. AgentScripts/
rm -f AgentScripts/trailer/shotlist.mjs
mv Film/Trailer "Film/Trailer old 13.56"
bash AgentScripts/go.sh
bash AgentScripts/trailer/trailer.sh sheet
bash AgentScripts/trailer/trailer.sh record
bash AgentScripts/trailer/trailer.sh film
```
- The `mv` is needed: `record` skips a shot that has a file, and the names are partly the same.
- All ten files of `Assets/Editor/Trailer` go together. New: TrailerBody, TrailerDemon, TrailerTurn, TrailerSparks. `Check/` stays here.
- One shot again: `trailer.sh record "16 neck" 22`, then `trailer.sh film`.
- Result: `C:/Users/neytp/Videos/All In trailer.mp4`; the old one is moved aside with its time in its name. When the check finds a fault the new film stays at `Film/Trailer/1920x1080/next.mp4` and the old one stays where it is.
- To drop a shot: take its `shot(...)` out of `shots` in `AgentScripts/trailer/plan.mjs`. Everything after it moves up by itself, words and sound too. Then only `film`.
- Safe to drop: 06 weld, 06 clock, 07 parade, 12 dragged, 20 scream. If the change does not play: the seven `breaking(...)`.

## Look at on the sheet
1. 16 still to 17 falls and 20 scream: DemonTurn in the empty gallery, never drawn outside Unity.
2. 06 weld and 22 dynamite: the splinters (TrailerSparks), and the last six frames of 22 are the flash.
3. How dark: 11, 12, 17 back. `faces`, `lamps` and `lights` per shot in plan.mjs.
