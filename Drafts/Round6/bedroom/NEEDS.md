# The bedroom: round bay, the chair of the host, a desk

## Put in place
1. Copy `Assets/Editor/Models/BedroomThings.cs`.
2. `node AgentScripts/fixes.js Drafts/Round6/bedroom/FIXES.md really` (22 blocks, only `Bedroom.cs`; tried, all fit).
3. `bash AgentScripts/go.sh`, then `bash AgentScripts/room.sh Bedroom` (models, bounced light, prefab, checks, pictures).
4. The scenes hold an unpacked copy of the room, so every scene with a bedroom has to be made again: hall and story, castle (`CastleSetup`), dinner (`DinnerSetup`), and what is built from those.

If the agent of the walls also changes `Bedroom.cs`, run `node AgentScripts/fixes.js` first without `really`. The round wall calls `Courses`, `Pierced`, `Voussoirs` and `Hewn` of `Bedroom.cs`, so a new look inside those comes along by itself.

## Where things are, in the room (origin on the floor in the middle, bed at +z, way in at (0.5, 0, -5))
| What | Place | Turn | Note |
|---|---|---|---|
| Armchair, `Bedroom night chair` | (-3.55, 0, 3.00) | 78 | looks at the pillows; seat at y 0.47. Spot `Night chair` (-3.55, 0.5, 3.00), 78 |
| To stand in front of it | (-2.65, 0, 3.05) | 78 or 258 | free |
| Little table with cup and opera glass | (-3.50, 0, 2.20) | 60 | top y 0.56 |
| Desk, `Bedroom desk` | (3.10, 0, 4.40) | 180 | back to the wall, top y 0.77, night book at (3.12, 0.78, 4.02) |
| Chair at the desk (the old one) | (3.05, 0, 3.36) | 14 | |
| To stand at the desk | (3.05, 0, 2.75) | 0 | Spot `Desk` |
| Bay | middle (-4.35, 3.35), radius 1.5 | | stays within x -6 and z 5; bench at radius 1.08 to 1.5, y 0.5. Behind the windows the piece of night reaches 0.45 m past the wall, as it did |
| Tapestry | wall behind the bed, x -2.5, y 1.4 to 3.4 | | |
| Four portraits of sleepers, the last without a head | over the desk, y 2 to 2.3 | | |
| Nightcaps, two hooks free | right wall, z -3.15, y 1.78 | | |
| Stool with teeth in a glass, and a bell | (1.90, 0, 4.12) | | |

For the story: the seat has a hollow, the arms are worn with four scratches each, the cloth has the stain of a head, two shoes are worn into the rug. In the night book every stroke is an hour that somebody slept; the right page has only begun.

`The room is used twice`: the friends have the same bedroom, with the same chair in it.

## Checked outside the editor
- `Check/compile.sh`: all game and editor scripts, 0 errors.
- `Check/run.sh <folder>`: 13 ways and points of the story and the dinner keep 0.35 m or more from every box (a player needs 0.28). It also draws the pictures (`Shots/`).
- Moonlight, by rays that only stop at faces turned to the lamp, as the shadow pass does: it only comes through the window now. Before, it also leaked through the wall across the left half of the room.
- About 40,600 triangles more than now (shell 2,400 less, new things 43,000). One new light, `Desk`, range 3.2, without shadow. `Moon` moved to (-6.2, 2.9, 3.12), power 22 to 26.

## Look at in the editor
- The moon falls over the armchair onto the bed now, no longer on the middle of the room where the two are tied. If it is too dark there, raise `Lantern` a little.
- `Unwrapping` and the LODs of the new parts could not be tried here, nor cloth and stone patterns.
- `CastleSetup` looks for free wall for a vent by itself; it may pick another place.
