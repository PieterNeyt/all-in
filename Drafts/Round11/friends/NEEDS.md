# Friends: needs
## Order
1. Put `friends` at the end of parts2.txt, after `clip` if that goes in. New: `Assets/Scripts/Moves.cs`, `MovesData.cs` (64 KB, made by `Tools/write.mjs`). Changed by FIXES.md: Gait, OwnBody, Bags.
2. No prefab, scene, sound or network message changes. Nothing to rebuild.
3. **Put the credit line of LICENCES.md in the game's credits and the README before it is public.** CC BY asks for it.
4. Trailer: TrailerActor calls Gait, so it gets the clips by itself. To let whoever runs there look over his shoulder, add before `gait.Show(delta);` in `Act`: `gait.Fright = Mathf.InverseLerp(2.5f, 3.5f, Speed.magnitude);`. Not in FIXES.md, because `trailer` is not in parts2.txt. The shots have to be looked at again: arms and shoulders move differently.

## What it is
- Recorded people for the body, hips, arms and waiting: the big one heavy with his arms out, the nerd stiff and pigeon-toed and hunched when he waits, the tiny one hurried, the bro with rolling shoulders. Low and hunted are the same recording for all four.
- The feet are still planted by Gait and the clip follows the feet, so it runs at the speed of the ground. New for the feet: the heel comes down first, steps have their own length for each body, and wider and shorter with something big.
- Hunted: 1 when he hunts you or hunts in your room, up to 0.6 in the last 40 % of the night. Then they look 97 to 106 degrees back, about 10 % of the time.

## What stays
- The view from inside: the same to the last digit in all 16 tests. The host too: he gets no clip.
- The body and hands with something big in both arms, and hands at loot. Turning on the spot: the set has no recording of it, only the shoulders now lead a little.
- Jumping, sitting, lying, stairs steps, the direction of the head (except when hunted), blinking.

## Measured (Check/before.log, after.log; places 20 times a second, glided, drawn at 60)
- Slip 0.0 cm walking, running, crouching, in a curve, before and after. In a start or stop at most 15.3 before, 17.1 after; going up 8.4 before, 12.6 after.
- Shoe in the floor at most 4.0 before, 4.6 after (flat). On stairs up to 21.5 before, 22.5 after, for a moment.
- Arm in the body while running: the nerd 17 % of the time before, 0 after.
- Hand jolts walking 2.8 to 2.2 cm, running 4.3 to 2.5, low 1.4 to 0.3; going up stairs worse: 1.5 to 7.0 (the bro's big swing).
- Loot in the body with the table of `clip`: 167 of 8640 moments over 1 cm before, 160 after. Taken with `clip` as it was at 14:31.

## NOT proven
- Nothing ran in Unity, nobody saw it move there. Real delay and lost packets were not tried.
- Lower legs touch a bit more in a turn on the spot (25 to 53 % of moments, was 26 to 48) and sideways (0 to 17, was 0 to 15).
- Hands of the big one flip over on a bust: that comes from Grips in `clip` and is there without this part too.
- What it costs a frame was not measured.

## Again
`bash Check/draw.sh <folder> motion|own|strips [walks runs afraid ...]`; `FIX=0` is without this part.
