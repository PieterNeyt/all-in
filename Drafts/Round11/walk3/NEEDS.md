# walk3: what it needs

1. After walk, and one thing in Gait.cs, which I do not touch. walk makes the rhythm even only for others (`HasMoves` is off for `IsOwn`), so your own feet still limp in curves (300 and 183 ms in turn) and stumble up the stairs. Now that the sound follows the feet you would hear that. In four places of the code of walk `HasMoves` has to become `moves != null`; arms and body of the own view stay as they are:
   - `if (HasMoves) length *= ...` in Step
   - `if (HasMoves) share = ...` in Step
   - `bool MayLift(int i) => !HasMoves || ...` becomes `moves == null || ...`
   - `return 52f * Ease(HasMoves ? ...` in HeelUp
   Measured with that: Check/after.log. Without walk and without this: Check/alone.log. Without it, leave this part out.
2. No scene, prefab, model, sound or network change. Footfalls is added by OwnBody.Start.
3. Look and listen in play: walk, run, crouch, curves and stairs as each of the four; look down at your feet; jump; turn fast with the torch; the same with "Reduce camera movement" on.
4. With two computers: the steps of the other are heard now. They were silent before. Are they too loud next to the hunter, then lower the 0.3 to 1 in Player.Landed for them.

Measuring again: `WITH=walk TRY='<sed of point 1>' bash Check/run.sh`. Compiling: `bash check.sh walk`.
