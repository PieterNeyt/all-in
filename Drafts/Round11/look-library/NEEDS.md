# look-library: library and arched corridor

## To put in, in this order
1. Add `look-library` at the end of `parts.txt` and merge as usual (`node Drafts/Round11/merge.js $(cat Drafts/Round11/parts.txt)`): one new file `Assets/Editor/Models/Scars.cs`, 20 blocks in `FIXES.md`. The order with `light-rooms`: both ways fit. Compiled with all of parts.txt, and with `light-rooms look-bath look-gallery look-hall look-library` behind it: 0 errors both times.
2. In Unity: `RoomMaker.Make("Library", true)` and `RoomMaker.Make("Arched corridor", true)` (the loop in night.sh does this). `true` is needed: there are three new prefabs (Library torn case, Library torn shelves, Library reader) and the shells, the lectern, globe, lamps, rug, runner and crack door changed.
3. `NightSetup.Build()` (`bash AgentScripts/night.sh scene`).
4. `bash AgentScripts/night-look.sh`, both rooms.

## Library
1. Every wall was the same row of books: two bays on wall 7 are torn empty, with four nails through the wood.
2. The trail was a row of separate blobs: now one smear with two heel lines, from the book to the secret case.
3. The open book is the focal point: two bloody hands pulled off the old page, a stain on the step.
4. Somebody sits under a sheet on the chair that faces the books by the next door, the head past the chair back.
5. Flat floor: 22 torn pages around the book; the thin bright metal lines are dull.
6. The rug (loot below it) looked like a black hole: dark red.
7. The bright blue globe and the glowing lamp shades are muted.
8. Two webs hung in the air under the gallery: gone.

## Arched corridor
1. Focal point: a narrow cage with somebody in it hangs from the arch at z 4.8, dark against the moonlit end. Lowest point (the hand) about 2.9 m high.
2. A trail from the hall door to the door on the chain.
3. Four fingers around the edge of that door.
4. Hands and nails sat on all 24 sides of the arches: only on the two beside that door now, low.
5. The wet end of the carpet shone white: less gloss.
6. The hanging threads began in mid-air: now under an arch.
7. The black spikes under the ledge: from 5 to 2, and shorter.

## Triangles
Thousands, before -> after, in brackets with light-rooms as well.
| Room | whole | in view, average | worst view | shadows |
|---|---|---|---|---|
| Library | 298.1 -> 296.5 (292.2) | 112.5 -> 112.1 (95.5) | 186.7 -> 185.2 (183.0) | 289.2 -> 287.4 (253.0) |
| Arched corridor | 143.1 -> 145.0 (115.1) | 69.0 -> 69.3 (53.0) | 104.5 -> 105.7 (81.9) | 166.6 -> 166.6 (137.3) |

No line of lamps, loot, hiding places, doors or solid boxes changed. Median light in the drawn views differs at most 1.2 points, except close in front of the reader.

## CHOICES
- The reader, the cage and the fingers never move and do nothing. They are not in the plan.
- The reader's lap and feet stick out about 0.2 m in front of the chair's box, towards the books.
- Which set of books stands where shifts a little in the whole library.
- The bright plaster beside the doors is left to `look-bath`. My after pictures were made with an own darker colour there that is no longer in.

## WANTS
- The glass of the wall lamps still glows in the last minute, while their light is out (look_arched_corridor_last_door.png).
- All hideout furniture has the same stain, hand and nails on top: two or three variants would help (`Hideouts.cs`).

## NOT proven
- Nothing ran in Unity: no bake, no frame time, no walking. The gloss of the wet carpet does not show in my drawings.
- Together with the other look- parts it was only compiled, not drawn.
