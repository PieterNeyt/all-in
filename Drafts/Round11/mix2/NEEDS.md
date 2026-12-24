# mix2: after the build of 13:12
**No FIXES.md: nothing in the code has to change.** The build has the last state of `mix` already. This file and REPORT.md here replace those in `mix/`, which are of before.

- `Body dragged`: the one of `mix` (`Dragging.cs`) is gone from Merged and from Assets. Only `caught` plays it now, in `Hunter.Drag`.

## Sounds to make, before anybody plays
```
unity command --project-path . script eval --timeout 1200 'return LootSound.Make("Porcelain breaks");' </dev/null
unity command --project-path . script eval --timeout 1200 'return DemonSound.Make("Demon step");' </dev/null
unity command --project-path . script eval --timeout 1200 'return NightSound.Make("Host step");' </dev/null
```
1. `Porcelain breaks` 1 to 4: **needed**. Without it the game stops with an error when a doll, jar or dentures fall. A plain `LootSound.Make()` makes it too.
2. `Demon step` and 3. `Host step` 1 to 4: the files exist, so nothing breaks, but they are the old, soft ones. **A plain Make() or `night.sh sounds` skips them: the name must be given.**

Then `bash AgentScripts/night.sh scene`: the mixer of the scene holds a list of its sounds, so a new file is only found after that.

## Every name checked
`node Drafts/Round11/mix2/Check/names.js` compares the names in the code of Merged with the files. Only `Porcelain breaks` had no file. It does not see names that a scene or a model carries (curios, small rooms); those belong to the old parts, except for the drawers of the bedroom, that are in it.

## CHOICES
- Tension: he hunts you = 1 (hunted music and scared breath), near you at most 0.5 from 14 to 3 m, also when he hunts a friend. 0 in the bedroom, when tied, when he has you, and outside the hunt. Up within 2 seconds, back within 5.
- Quiet: at first about 20 s with music and air and 45 s without, at the end 40 and 12, each 30% longer or shorter. It ends when he comes near, so music that comes back can give him away.
- In a quiet stretch the air is really 0. Steps, doors, the clock, rain and the far sounds stay.
- Host step, music and air also change in the old scenes with a Mixer.

## Still open
- The tick of the hall clock (-41) goes on in the silence. The bell is only heard by whoever rings it.

## NOT proven
Measured, not heard. Nothing ran in Unity, also not Tension.
