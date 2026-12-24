# Light rooms: what has to happen to put it in

## Order
1. After all parts of `Drafts/Round11/parts.txt` (so after `light` and `../Round10/triangles`). Copy `Assets/`, then the 40 blocks of `FIXES.md`. On 24-12 they fit both the merged parts and the project as it stood in `Assets/`.
2. Compile, then make again (the triangles are in the saved meshes): the rooms Bedroom, Arched corridor, Library, BathHouse, Chair room, Portrait gallery, Dining hall; the shared models Doorway and its five broken ones, both Armours, Fire basket, Wall lamp; the hall, because it uses `Stonework` and the shared models. Then the castle, hall and dinner scenes.
3. Look at the bath tiles from close by, and measure the frame time in one room before and after.

## Numbers
Thousands of triangles, counted outside Unity. "Before" already has Round10/triangles in it. "In view" is the average of the views the count takes; nothing is hidden by walls. "Shadows" is all sides of the lamps with shadow, at level 4.
| Room | shell, full | whole room, full | in view | worst view | shadows |
|---|---|---|---|---|---|
| Bedroom | 84.1 -> 79.7 | 202.7 -> 194.5 | 80.0 -> 75.0 (-6%) | 131.5 -> 125.0 | 152.0 -> 152.0 |
| Arched corridor | 63.9 -> 41.9 | 143.1 -> 113.3 | 69.0 -> 52.7 (-24%) | 104.5 -> 80.8 | 166.6 -> 136.5 |
| Library | 68.4 -> 68.1 | 298.1 -> 293.9 | 112.5 -> 95.9 (-15%) | 186.7 -> 184.5 | 289.2 -> 254.7 |
| BathHouse | 103.9 -> 55.4 | 197.1 -> 144.9 | 114.0 -> 66.7 (-41%) | 149.6 -> 99.5 | 93.9 -> 61.2 |
| Chair room | 56.0 -> 49.6 | 240.9 -> 230.7 | 87.1 -> 75.0 (-14%) | 150.6 -> 143.4 | 77.7 -> 74.3 |
| Portrait gallery | 57.8 -> 47.6 | 428.4 -> 316.7 | 115.6 -> 81.2 (-30%) | 231.6 -> 173.4 | 103.9 -> 89.5 |
| Dining hall | 178.4 -> 144.5 | 645.2 -> 536.0 | 174.6 -> 131.9 (-24%) | 341.5 -> 285.0 | 112.4 -> 85.1 |

What Temp/night.log complained about:
| | night.log | with Round10 | now |
|---|---|---|---|
| Bedroom shell | 247.7 | 84.1 | 79.7 |
| BathHouse shell | 187.5 | 103.9 | 55.4 |
| Arched corridor | 171.1 | 63.9 | 41.9 |
| Bedroom bed | 140.0 | about 20 | not touched |

Per model, full detail: dining hall post 4.9k -> 2.5k; armour body 17.5k -> 11.8k (level 1: 11.9k -> 7.6k); fire basket 6.4k -> 4.8k; wall lamp holder 3.6k -> 2.3k; bath tiles 32.1k -> 12.8k; the bath 23.3k -> 8.5k; one half of the corridor arches 21.4k -> 10.5k.

## What it does
- `Model.Spread`: a large part becomes pieces of about 8 m with the same name, so what is behind you is not drawn. What hangs together stays together: no slits. The pieces are children of the first one.
- `Spare.cs`: a rounded stone of 44 triangles, a wall tile of 4, a floor tile or brick of 2, a raised line without its hidden back.
- `Spare.Rough`: the simplifier may go twice as far. Only where I looked and saw no damage.

## CHOICES
- Bath tiles have a slanted edge only at the top; the joint is a little wider instead. This is the change you see most from close by.
- Doorways stay at 8k to 9k and their leaves at 3.8k. Going rougher saved about 1.5k each, but moved the edges of the stones, right where everybody looks.
- Not split: the hall (`HallPlaces` puts a collider on the FIRST part called "Walls") and the windows of the dining hall (`EscapeSetup` stops on a piece without glass).
- Tried and taken out because it showed: rougher armour (holes, torn rims), bedroom vault (a false shadow over the ceiling), chair room ribs (crooked), chandelier, beam heads and roof irons (white patches), library dome (gold lines in dashes).

## WANTS
- `HallPlaces` that loops over all parts called "Walls": then the hall can be split too.
- Still heavy: armour bodies, chandelier frame 12.6k, doorways, the vault and walls of the bedroom, library books together.

## NOT proven
- Frame time: nothing was measured in Unity. Fewer triangles does not say how many of the 35 ms go away. The hall itself was not counted; it only gains through armour, fire baskets, wall lamps, thresholds and bricks.
- A split room has more parts (Dining hall 240 -> 254, Library 282 -> 294), so a few more draw calls. Not measured.
- The pictures come from an own drawing program with simple light, not from the shader of the game. Drawn at eye height, still pictures only: the change from one level to the next while walking was not seen.
- The bedroom was counted without its toilet and clock (not in my test).
- The film: `Spread` and `Rough` do nothing for film models, but the lighter rivets, rims, bricks and stones do reach film models that use them. Not looked at.
