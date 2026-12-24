# mocap: needs
## Order
1. Order: parts3.txt, `mocap` after `gait` and before `turn`. `DemonGait.cs` is replaced (it starts from gait's), `DemonMoves.cs` and `Assets/Resources/Demon moves.bytes` (96 KB) are new, FIXES.md adds two names to the bill.
2. Put the lines of CREDITS.txt in README.md and HELP.txt: CC BY 4.0 asks for the name. The bill has one credit for `mocap` and `friends`.
3. Nothing to rebuild: no prefab, scene, sound or message changes. Every public name of DemonGait is the same.

## What it is
Body, arms, head and the rhythm of the feet come from recordings. Where a foot stands is still computed, so nothing slides at another speed.
| Danger | walks | hunts | stands |
|---|---|---|---|
| 0 | Stiff_FW | Stiff_FR | Stiff_ID |
| 0.5 | DragLeftLeg_FW | DragLeftLeg_FR | DragLeftLeg_ID |
| 0.8 | OnToesCrouched_FW | Zombie_FR | OnToesCrouched_ID |
| 1 | Dinosaur_FW | Dinosaur_FR, and from 0.93 on four legs the gallop of a wolf | Dinosaur_ID |

In between they are blended. Recorded were 0.6 to 1.3 m/s; faster means longer steps, as animals do it (Alexander).
Still code: how his paws swing on four legs, the drop onto them, stairs, the arm that drags, the look over his shoulder, the twitches.

## Better and not (Check/before.log, Check/after.log, Pictures)
- Clearly better: 0.5 to 1 on two legs. Little difference: the host at 0, and on four legs.
- Slip straight on, on two legs: average 0.3 to 1.0 cm, worst 1.7 (before 0.0 to 0.7, worst 2.3).
- Step sounds are on the footfall, 1 in 41 on four legs excepted.
- Turning on the spot at 300 degrees a second: a leg turns at most 10, 8 and 8 degrees a frame at danger 0, 0.7 and 1 (before 8, 10, 9).
- On stairs no leg flips any more: at most 22, 22 and 35 degrees a frame (before 131, 49, 179). Running straight on a flat floor is up to 24.
- Stairs are still the weak spot: the host's foot slides up to 43 cm (was 37), on four legs a hand up to 47 (was 49).
- When he drops on four legs an arm turns up to 28 degrees in one frame (was up to 73).
- After the film of `turn` his body is the same to 0.0 cm as without it. Hunting at 6.6 m/s he is on four legs in the first frame, and then turns at most 17 degrees a frame. Standing or slow he is on two legs: that change falls in the cut to black. (`TURN=1 bash Check/look.sh <folder> handover`)

## NOT proven
- Nothing ran in Unity. Movement was judged from rows of pictures, nobody saw it move.
- Positions 10 and 20 times a second were imitated, two computers not tried.
- Cost of DemonGait outside Unity: 2.5 before, 3.0 microseconds a frame after.

## Again
`node tools/make.mjs <folder with style100/*.bvh and wolf/a.glb> "Assets/Resources/Demon moves.bytes"`, `bash Check/look.sh <folder> measure fast sheets front`; `FIX=0` is as it was, `BASE=<folder>` another copy than Merged.
