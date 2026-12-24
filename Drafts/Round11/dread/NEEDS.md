# Dread: how to put it in

After all of `parts2.txt`: add `dread` at the end.
1. `node AgentScripts/fixes.js Drafts/Round11/dread/FIXES.md really`, and copy `Assets/`.
2. In the editor, everything saved, not playing: **Hotel/Parts/Dread** (`DreadSetup.Put()`). It makes 5 sounds, puts `Dread` on the hunter in the Night scene and gives the sounds to every mixer. **Without this step the night throws**, because `NightScares` asks `Dread.Now`. When the Night scene is made again, `HunterSetup` does it, but the sounds have to be made before (`DreadSound.Make()` belongs next to `ScareSound.Make()`).
3. Try: Tune menu, **Night/Dread/...**: a button for each, and "Now" shows what waits. "Somebody at a door" and "The last door again" need their place: a lit shut door 9 to 22 m away outside the picture, or a door you opened 12 to 60 s ago.

Nothing goes over the net: no other build of the friends is needed for it, and each has his own.

## To look at and listen to by hand
- Loudness of "Breath beside" and "Whisper beside": made by numbers, nobody has heard them. `Drafts/Round11/ambience` plans recordings "Breathing close" and "Whispers behind": another name in `Dread.Breathe` / `Whisper` is enough.
- How the figure stands (head 24 degrees down, arms hanging) and whether a lamp behind it makes it dark enough.
- How often a shut lit door 9 m away exists: the ring has small rooms, so the figure may be rare. `Nearest` in `DreadShape`.
- Whether the lean of 9 degrees shows, and turns round the middle, for every portrait.
- Cost: not measured. It looks 4 times a second; each look asks `House.Hear`, which makes five small arrays. Making the figures costs once, at the start.

## Simulation
`bash Check/sim.sh 60`; needs the merged game in `work/copy` (Base, Contract, then every part of parts2.txt with its FIXES, as check.sh does). It has the real `DreadRules` and `HunterRules`, and simple players. When somebody looks round, or is near a door he opened, is a guess there.

Outcome (60 people, five nights each): 1.5 a night alone, 1.6 with four who split up, 1.3 with four side by side; none in 11 to 17% of the nights, never more than 5; never the same twice in a row; at least 24 s apart, usually over a minute; first after 39 s. Silence: about 3 times a night, half of them under 5 s, the longest 54 s, 12 to 17% of the time outside. The two old scares of `NightScares` are not in these numbers; in the game they count as one of the five.
