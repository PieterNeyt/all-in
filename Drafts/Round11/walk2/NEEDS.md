# walk2: needs
1. Copy `Assets/Scripts/Night/DemonGait.cs` over the present one (made from the Assets of 24-12, 15:41) and apply FIXES.md (DemonLook, DemonTurn, TrailerDemon; one line each). No prefab, scene, model or message changes.
2. Film the shots with him on two legs again: 01, 11, 12 and the others he walks in.

## What was wrong in the trailer
- 11: hips dropped and rose 15 cm in every step, chest and hips were one stiff block, the foot came down flat.
- 01, 12: hands stood out beside him with bent wrists (the trailer turned the arms 7 degrees further out). Dragging he walked upright, as if it weighed nothing.

## What changed
- The heel comes up further before the hips sink. The heel lands first. The hips go over the foot that stands and turn with the legs, the chest turns against them.
- As host the arms hang and swing from the legs: upper arm, then lower arm, then hand. With claws they swing with it too.
- Dragging he hangs forward into it, low, the shoulder of the full hand back.
- Walking, a foot only lifts when the other one stands. Running, only when the other one is nearly down.

## Numbers
Check/before.log, before-all.log and after-all.log; made outside Unity, positions 10 to 15 times a second.

## Not proven, not better
- Nothing ran in Unity; judged from rows of pictures.
- Stairs at danger 0.7: a foot slides up to 35 cm (was 2). At danger 0 it is 29 (was 43).
- Start and stop at danger 0.4, 3.6 m/s: a lower leg turns 37 degrees in one frame, once (was 20).
- Curves at 2.6 to 4.3 m/s: both feet still off the floor for 67 to 117 ms, 2 to 5 % of the time.
- Dragging, his hand is still up to 34 cm from the ankle he holds in this test (was 42).
- `bash Check/go.sh`, `bash Check/compile.sh` do it again.
