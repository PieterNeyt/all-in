# caught: needs
## In this order
1. Put `caught` at the end of parts.txt and merge (27 blocks, `DemonScare.cs` replaced, `DragPose.cs` new). Nothing in the network messages or HunterRules changes.
2. `Demon.Build()` (Hotel/Night/The demon): his snout is smaller. ScareModels.Make is not needed.
3. Only when "Body dragged" or "Heartbeat" is missing from the list of the Mixer: `MixerSetup.Refresh()`. DemonLook stops at its start without them.
4. `night-look.sh` (scare) and the hunter trial of TryNightLoop. No scene has to be built again.

## What was wrong
- Nothing happened between 0.32 and 0.85 s. Now: head round 0.16, scream 0.36, closer, teeth together 1.0, second lunge 1.1, over you 1.48, black 1.76 to 2.0.
- The straight edge before his eye was the wing of his nose with its skin stretched to the eye socket (DemonSkull.After).
- In the drag you looked away from him, at an unlit floor. Now on your back, feet first, one ankle in his hand.

## CHOICES
- After 3.4 s he turns round and looks at you for 1.6 s, with a growl.
- Dragged you can look around a little (35 aside, 20 up); nothing else.
- The lamp of the scare (exists, no shadow) hangs over the floor during the drag, only on the screen of whoever is dragged: `DragLight` in DemonLook. More or less light: only that number.
- For friends he stands before the victim during the 2 s of the scare; before, the victim lay down at once.
- "Reduce camera movement": no jolts, less trembling, no bouncing. "Jump scares: Fewer": further away, no bite, no trembling, a growl. The light goes up once and down once, no flicker.

## NOT proven
Nothing ran in Unity. Drawn outside Unity with the real models, the scare light matches the pictures of Unity; the drag is in a bare corridor, not in a real room, and without his own faint light. Not tried: corners, door frames and stairs in the drag, walls that shorten the leg, sounds, two computers, being freed halfway, frame time.
With the big one his belly covers part of the floor.
