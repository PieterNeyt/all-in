# gait: needs
## Order
1. Put `gait` at the end of parts.txt and merge. One file is replaced: `Assets/Scripts/Night/DemonGait.cs`. There is no FIXES.md. Every public name stays as it was (DemonLook and TrailerDemon call it unchanged).
2. Nothing to rebuild: no prefab, scene, sound or network message changes.

## What was wrong (Check/before.log, Pictures/before)
- At every start, when he drops on fours, and at danger 0.8 to 1 while walking, one foot stayed so far behind that `Walker.Stand` pulled his hips to 7 cm above the floor: he fell flat on his belly while running.
- Hands dropped on the floor from wherever they were last, often metres behind him.
- Feet slid 9 to 170 cm a step, stood 2.4 cm in the floor, thighs turned half round in one frame when they came level, and a twitch moved his head up to 27 cm in one frame.
- Steps landed on their own timer, so up to 20 of 21 step sounds came more than 2 frames away from the foot.

## What it is now (Check/after.log, positions 10, 20 and every frame a second)
- Slip on a flat floor, average / worst: 0.8 / 4.7 cm on two legs in sharp corners, 0.7 / 2.3 cm straight on. On fours 0.0 straight on, hands 6.7 worst in corners.
- Steps grow with the speed (Alexander: 2.3 x leg x (v2 / g leg)^0.3), so 1.7 m a cycle at 1.6 m/s and 4 m at 6.6 m/s.
- Host: long, even steps, still arms, upright; at 3 m/s he no longer holds his arms out. From 0.3: one leg late, turned in and low, the other stamps, every stride another length, one arm gives up now and then. On fours: a gallop on claws and toes, and a leap when he drops.

## CHOICES
- The host keeps his arms down until danger 0.3, and holds them out fully from 0.5.
- On stairs his steps are up to 40 % shorter.

## Techniques
Used: steps from the Froude number, rolling over a fixed toe, landing place predicted from speed and turning. `Steady.Measure` was not run: it needs the editor.

## NOT proven
- Nothing ran in Unity. Two computers not tried; the network was imitated (irregular positions, the same glide as in Hunter).
- **Stairs are the weak spot**: on fours a hand slides up to 49 cm, the host's foot once 37 cm, and a lower leg can still turn round in one frame.
- In sharp corners and when he starts or stops on fours, an upper arm turns up to 73 degrees in one frame.
- Cost of DemonGait itself, outside Unity: 1.7 to 2.1 before, 3.1 to 4.3 microseconds a frame after, with fewer raycasts (on fours 2.8 to 2.3 a frame). Not measured in Unity.
- Whether his head stays on you: his aim is unchanged, only its jolts are gone.
- Step sounds: on the footfall within 2 frames, 2 of 13 on stairs excepted. Nobody has listened.

## Again
`bash Check/look.sh <folder> measure [fast] sheets front beat cost`; `FIX=0` is as it was. The planks in the pictures are half a metre.
