# look-gallery: Portrait gallery and Dining hall
For the second build. State: done. Nothing of it ran in Unity.

## Order
1. Add `look-gallery` after all parts of parts.txt; with `light-rooms` or without, before or after it, no line is shared. 3 new files, 18 blocks (written by `Check/fixes.mjs`, do not edit FIXES.md by hand).
2. Make again: `RoomMaker.Make("Portrait gallery", true)` and `RoomMaker.Make("Dining hall", true)` (new models come along, bounced light too).
3. `NightSetup.Build()`. The old castle and dinner scenes only when somebody still uses them.
4. `bash AgentScripts/night-look.sh`: both rooms.

## Dining hall: what was wrong, what changed
1. Pale empty floor before the table: a torn red carpet with worn diamonds leads from the door to the table.
2. Nothing to fear: five guests in table linen hang head down from the mouths of the dragons, two cords are empty. Lowest point about 2.8 m, nobody walks into them.
3. A trail from the first empty cord to the vent in the front corner, bloody hands around it, drips below the others.
4. No focal point: seven candles on the rays above his empty chair, visible from the door. They have no lamp; they flicker and go out with the nearest one.
5. Floor the same everywhere: the ways to both side doors are walked clean, the rest is dirtier (colour only).
6. Empty table: a sunken, mouldy cake; two hands that were pulled off the end of the table.

## Portrait gallery
1. The empty frame was a black box: now he stands in it, horns and eyes burnt into the wall cloth. The hole with loot is his body.
2. The corridor painting comes three times on the way there: far away, nearer, close by.
3. The same portraits and castles side by side: five hang with their face to the wall, two are clawed open, three are gone (clean patch and nail).
4. Above the far door the supper is over: the chairs are empty and only he is left.
5. A trail from the frame over the runner to the door of the hall.

## Numbers (thousands of triangles, counter of light-rooms)
| | view average | worst view | shadows | parts |
|---|---|---|---|---|
| Gallery now -> this | 115.6 -> 109.6 | 231.6 -> 217.0 | 103.9 -> 104.2 | 188 -> 181 |
| Gallery with light-rooms -> both | 81.2 -> 77.6 | 173.4 -> 164.9 | 89.5 -> 89.7 | 186 |
| Dining now -> this | 174.6 -> 175.8 | 341.5 -> 344.8 | 112.4 -> 112.9 | 240 -> 256 |
| Dining with light-rooms -> both | 131.9 -> 133.1 | 285.0 -> 288.3 | 85.1 -> 85.6 | 254 -> 270 |

Brightness drawn with the lamps and bake: gallery the same within 0.1. Dining seen from the door mean 12.2 -> 11.8, median 8.4 -> 7.6 (the carpet is darker than the stone); its other views within 0.2.
No lamp, loot place, hiding place, door or solid box changed.

## CHOICES
- Hanging guests and cake are not in the plan; they are scenery without collision and cannot be taken. Too much? Take `Hanging()` out of DiningHallDread.cs, and the trail with it.
- The figure in the paintings has the horns of the demon, so the gallery announces him.
- Portraits that open to a loot hole all stay. Clawed portrait 2 (left, z -8) hangs behind the cupboard, like the one before it.

## NOT proven
- The look in the shader of the game, frame time, and the flat stains for flicker from far away (3 to 10 mm above what they lie on).
- Thrown or dropped loot falls through the cake.
- The hands on the end of the table were not seen in a picture from close by.

## Check
`Check/run.sh before|after|both Gallery|DiningHall <folder> <name:eye:target>`, `Check/views.sh`, `Check/count.sh`. Pictures: left before, right after; names with "after" are close by.
