# What has to be done to put it in

1. Merge order: `dread`, `crack`, `turn`, then `ambience`. It does not fit without them or before them. The evals after that are in MAKE.txt.
2. The `.wav` files go to `Assets/Sounds/Real/`. RealSound.cs has to be compiled BEFORE they are imported; if they came in together: right-click the folder, Reimport.
3. `MixerSetup.Refresh()` in the editor, or build the scenes again. Without it the Mixer has no "Bed hall" and stops with an error in every frame.
4. Doors and the great hall get the real creaks only when their scenes are built again.
5. 60 MB of .wav goes into the repository (LFS), about 7 MB into the game.

## In dread and the turning
FIXES.md 4 puts "Whispers behind" in dread's whisper, and "Turn strings" (Strings screech 2, faded out before the silence at 6.8) at 3.72 s of the turning. The short version of later nights does not have it.
"Whisper beside" of dread is then no longer used. "Strings screech" 1 to 3 still play nowhere by themselves.

## Not heard by anybody
Nobody listened to anything. Measured are peak, loudness, seams, and the pictures of the sound. Listen first to: Bed library dread (whispers inside), Whispers behind (are they whispers?), Rats (put together from two squeaks), Old door creaks at a door that opens fast.
Sliders: "Sound/Real beds" (0.5), "Sound/Air" (0.7).
