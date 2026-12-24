# clip2: what it needs

- Copy nothing, apply FIXES.md against the present Assets. No scene, room or model to make again. The old blocks do not overlap with walk3, polish or doors.
- `Check/` calculates with every BoxCollider of the real Night.unity and a copy by hand of NpcRoomGround in JS: `node Check/night.js` is before, `node Check/night.js after 15 2` is after. `Check/run.js` is all rooms, `Check/stand.js` where people are put.
- Compiled outside Unity against the present Assets plus these blocks: 0 errors. Not run in the game.
- Look in play: be dragged past the chairs of the chair room; put something down against a wall and on a narrow shelf; walk against a wall with the teapot.

## Not solved
- Dragged on a stair: he lies flat at the height of the demon, so in the steps. Needs a slope in DragPose.
- The bed stands in the legs of the demon who leans over one of the two in the middle (his feet are 32 cm in the bed box). Only that player sees him, and he looks at the face.
- What a friend has in his hand still goes into a wall (Grips.Carry), only your own is pulled back.

## Measured, first two nights (box colliders, his height from 45 cm)
```
before
Hall              middle inside 0.12% {"Blocks/Stair railing":7,"Blocks/Wall":75} | drags that go through something 45/150 steps 5.1% | dropped loot >5 cm in 3%
Arched corridor   middle inside 0.69% {"Solid/Cupboard":73,"Things/Hideout cupboard/Hung/Leaf":106,"Scenery/Touch the crack door":3} | drags that go through something 34/150 steps 8.8% | dropped loot >5 cm in 3%
Chair room        middle inside 0.01% {"Solid/Cupboard":2} | drags that go through something 86/150 steps 20.6% | dropped loot >5 cm in 6%
Portrait gallery  middle inside 0.04% {"Solid/Curtain":1,"Things/Hideout chest/Lid":8,"Solid/Chest":2} | drags that go through something 32/150 steps 6.2% | dropped loot >5 cm in 2%
Crypt             middle inside 0.06% {"Things/Crypt standing coffin/Lid":7,"Solid/Standing coffin":3,"Things/Hideout curtain/Leaf":3,"Solid/Curtain":1,"Things/Crypt double room/Leaf":3} | drags that go through something 38/150 steps 5.6% | dropped loot >5 cm in 2%
after
Hall              middle inside 0.01% {"Blocks/Slope":4} | drags that go through something 30/150 steps 1.0% | dropped loot >5 cm in 3%
Arched corridor   middle inside 0.00% {} | drags that go through something 21/150 steps 3.1% | dropped loot >5 cm in 1%
Chair room        middle inside 0.00% {} | drags that go through something 74/150 steps 4.0% | dropped loot >5 cm in 0%
Portrait gallery  middle inside 0.00% {} | drags that go through something 23/150 steps 5.2% | dropped loot >5 cm in 1%
Crypt             middle inside 0.00% {} | drags that go through something 23/150 steps 0.9% | dropped loot >5 cm in 1%
```
