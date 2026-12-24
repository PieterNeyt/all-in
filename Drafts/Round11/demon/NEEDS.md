# Demon: what it needs

## Order
1. `FIXES.md` (6 blocks, on `Assets/Editor/Models/Host.cs` and `Sculpt.cs`), then copy `Assets/`.
2. Menu `Hotel/Night/Demon sounds` (`DemonSound.Make(...)`), menu `Hotel/Night/The demon` (`Demon.Build()`, makes `Assets/Models/The Demon.prefab`).
3. `MixerSetup.Refresh()`, or build the night scene after step 2: without the new clips `DemonLook` stops at its start.

## The scene (castle)
- Put `The Demon` prefab in the scene, once, before `NightBegin.Add`. Feet at y = 0 of the root.
- `NightScares` on an empty object, `Doors` = a Transform at a few shut doors of the ring, 1.3 m high. It throws without doors.

## The hunter
- During Locked and Stare he belongs to NightStare (see NEEDS.md of night).
- Every frame on every computer: `Become(danger)` and `Move(speed, lookAt, mood)`; he moves and turns the root over the floor himself.
- On the computer of whoever is taken, and only there: `demon.Scare(Crew.Now.View, () => ...)`. After 2 seconds `done` is called while the screen is still black: put the player elsewhere in there. Until then the player may not look around and the root of the demon must stay where it is.
- `Hand` is the hand that drags.

## Jumpscares
- He has you: `DemonLook.Scare`, as above.
- A bang on the inside of a shut door as you walk by, and a breath in your neck after 6 seconds of standing still: `NightScares`, starts by itself in `NightPhase.Out` after 40 seconds, each once a night, only heard by you. They use the sounds `Door banging` and `Breath behind`. No picture.
- `ScareShow` and `Scares` are not used: they are wired to the hall, the tourist and the story of the first castle.

## CHOICES
- Between the four looks (0, 0.5, 0.8, 1) the points are mixed in code and not by blend shapes, because the colours change too. It costs only while he changes or moves his mouth.
- Scale 1.2 is in the bones and not in the root, because Walker measures with local lengths.
- With "jump scares" off he stays further away and growls instead of screaming; with "calm camera" the view does not shake.

## WANTS
`Crew.Now.View` (public Camera, owner net): is in the Crew of net but not in the Contract, so demon only compiles together with net.

## Techniques
Used: vertex colours with the clay shader and its leather pattern, folds from a distance field, no LOD or optimising on what changes shape. Left out: blend shapes (see CHOICES), subsurface light and decals (cost).

## NOT proven
- Nothing ran in Unity: the prefab, the mixing of the points, the lamp of the scare and the loudness in the game. It compiles, and the pictures come from an own renderer outside Unity with other light.
- Measured outside Unity, on a flat floor: at most 1.29 m wide and 2.34 m high while he moves (doorway 3 x 3.8 m), a standing foot slides 0.02 to 0.33 m/s (most at the gallop of 5 m/s), and changing shape costs about 0.2 ms a frame. Sending the points to the video card comes on top and is not measured. Stairs and corners: not tried.
- Nobody has listened to the sounds; only peak and average were measured.
- `NightScares` and the scare with two computers.
