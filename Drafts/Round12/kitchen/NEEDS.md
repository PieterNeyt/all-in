# The great kitchen: how to put it in (later version)

## Order
1. After all parts of `Drafts/Round11/parts.txt`. Copy `Assets/`, then `node AgentScripts/fixes.js Drafts/Round12/kitchen/FIXES.md really` (18 blocks, fit on `Round11/Merged`).
2. Compile. In the editor: `Hideouts.All()` if not yet done, `PanSound.Make()` (Hotel/Parts/Pan sounds), `RoomMaker.Make("Great kitchen", true)`. This also makes the planks "Great kitchen lock", so before the next step.
3. Build the castle and night scenes again (`NightSetup`).

## What the wiring does
Room 7 of the ring, locked with planks. The crowbar now opens two rooms, so Gerald sells it until both are open.
`NightRing.Deal` got one rule: every locked room has a door to an open one. With six rooms, three locked ones could lie side by side, and then nobody could use his tool on the middle one. Tested: 16 sets of opened rooms x 1000 nights, 0 bad.
The rule relies on `night.Free` (corridor, chair room, gallery) always being open. A test that deals with fewer rooms open never ends.

## Choices
- Three doors in the plan, not two: every ring room needs one to the hall. There is stone behind it unless the room lies at a gate.
- 28 loot places; the developer panel wants 30 a room and will name this one.
- Nothing calls this room "Kitchen": the old story room has that name.
- No receiver as loot here: 22 cm long, its corner touches the bath mat of place 27.

## Not proven
- Nothing ran in Unity: not the pans, their sound, the notes, the lock, nor two computers. No frame time.
- The pans have no solid. Whoever walks through them only hears and sees it.
- Without `light-rooms` the count is higher. The room itself is 14,300 triangles, the doorways are the rest.

## Look again
`WALK=1 bash Check/run.sh check start:8:0.6,0.66,0.78:1:1` draws and tests, `bash Check/count.sh light` counts.
