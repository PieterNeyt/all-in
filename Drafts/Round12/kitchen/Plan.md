# The great kitchen (later version, not today's build)

## The idea: he has already measured you
Four person-shaped pastry cutters hang on the wall, life-size, in exactly the sizes of the four players, each with its cooking time. On the table lies a sheet of dough with a person cut out of it. A trail of flour footprints runs from the hole to a dark corner, where a gingerbread man of 1.8 m stands with real teeth. The dough walked there by itself.
Everything else says the same thing politely: the cauldron over the fire is laid out as a bath (steps, towel, bath mat, a rubber duck between the carrots), the scales go from SNACK to FEAST, the knives on the wall go from paring knife to as tall as a person, the oven has a door you can hide behind.
Afraid: every joke is about the player who looks at it. Laugh: everybody looks for his own cutter first.

## The danger: twelve hanging pans
A rack over the long table, six pans on each side, bottoms at 1.5 to 1.58 m.
- Who stands taller than a pan and walks against it sets off the row: it clangs, swings against its neighbours, and he hears it from 9 m.
- Pip (1.45 m) walks under them. Everybody else crouches, stays a metre from the table, or uses the gap in the middle of each side.
- The richest place (the platter) is on that table.
- The host is taller too: when he walks through them, they clang and everybody knows where he is.

## Floor plan (12 x 10 m inside, vault 5.6 m; one letter is about 0.5 m)
```
 z=+5   B B . O O . t t [ hearth: cauldron ] L L H H S S b b      N
        .           .    [bath: steps mat stool]              
        N cutter (gap)                                       C
 +2.5   G cutter         - - pans - -  - - pans - -          C
        D cutter         ============================       
 +0.9   P cutter         = dough (hole)  dome platter =      > NEXT door
        .                ============================       
 -1.2   .                - - pans - -  - - pans - -          K
 -2.6 < PREVIOUS door                                        w
        .                  (flour footprints ->)             w
 -4.5   A   sink + knives   console   scales   [HALL door]   M gingerbread man
```
B flour barrel, O oven (hide), t side table, L low cabinet, H ham cupboard (hide), S show case, b bin, C console with shelf, K chest, w bench, M man, A apron, N/G/D/P the cutters of the Nerd, the Bro, the Driver and Pip.

- Doors: Previous (west, z -2.6) and Next (east, z +0.9). Every ring room also needs a hall door (south, x +2.4): NightRing puts a wall behind it unless this room lies at a gate.
- Free ways: 3 m south of the table, 2 m north of it, 2.5 m at both ends, outside the pans. Two people with something large pass each other.

## Hiding places (5)
Oven (everybody), ham cupboard (everybody), below the table and below the sink (Driver), the Nerd's own cutter: behind it is a slot in the wall in which he fits exactly.

## Loot places (28)
| Nr | Kind | Most | Where |
|---|---|---|---|
| 1 | Open | L | silver platter on the table, with lettuce around it: whatever lies there is the main dish |
| 2 | Open | S | in the hole in the dough, where the heart was |
| 3 | Below | S | silver dome on the table |
| 4, 5 | Inside | S | two table drawers |
| 6 | Below | M | below the table |
| 7 | Open | M | bath stool |
| 8 | Inside | M | fire door in the left pier |
| 9 | Open | S | salt niche in the right pier |
| 10 | Inside | S | flour barrel |
| 11, 12 | Open, Below | M | side table |
| 13 | Inside | M | low cabinet |
| 14 | Inside | M | show case |
| 15 | Inside | M | bin |
| 16 | Open | S | shelf, east wall |
| 17, 18 | Inside, Open | S, M | console, east wall |
| 19 | Inside | M | chest |
| 20 | Below | M | bench |
| 21 | Behind | M | behind the gingerbread man: he swings towards you |
| 22 | Open | S | sink |
| 23 | Open | S | shelf above the sink |
| 24, 25 | Inside, Open | S, M | console, south wall |
| 26 | Open | L | the scales |
| 27 | Below | S | bath mat |
| 28 | Inside | S | pocket of the apron |

## Lamps (as in the chair room: two spots with a shadow, one without)
Lamp over the table (its shadows of the pans move when they swing), fire under the cauldron, moon through a high window on the cutters.

## Triangles: at most 60 000 in view (measured: 53 100 worst, 30 600 average, with light-rooms under it)

## Drawn views
`Pictures/above-great-kitchen.png` (from above, with the numbers), `Pictures/great_kitchen_Hall_start.png`, `_Previous_start`, `_Next_start` (from the doors, light of the game worked out outside Unity). The close pictures are brightened to look at the models.

## techniques.md
Used: few triangles with levels by `Model.Save`, colour in the corners instead of textures, few small warm lamps with darkness between them, one moving shadow (the pans before the lamp), solid boxes only, clicking the lid itself.
Left out: flicker, cookies, baked light and steam above the bath: each is a new system for the whole castle. No new techniques were looked up online.
