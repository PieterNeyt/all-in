# look-bath: what has to happen to put it in

## Order
1. After all parts of `parts.txt`, before or after `light-rooms`: they change different lines. New file `Assets/Editor/Models/Shrouded.cs`, then the 19 blocks of `FIXES.md`.
2. Make again: the five broken doorways ("Doorway 1" to "Doorway 5", `Shared.TornDoorways`; every ring room and the hall side get them), then BathHouse and Chair room with their things (`BathHouse.Things`, `ChairRoom.Things`) and their light grids. Then the night scene, because `ChairSetup` takes the chair meshes.
3. New models: "BathHouse hanging sheet", "Chair room guest". Nothing new to connect.

## Bath house
| Seen | Now |
|---|---|
| Bright squares of plaster with a cut edge around the doors, the lightest thing in the room | The plaster gets dark towards its edge and goes over into the wall; the pale stones of the arch stay, so the door is what one sees |
| No focal point, nothing to be afraid of | Below the broken pane, over the deep end: somebody tied in a sheet, by the feet, one arm out |
| Puddles and wet footprints like grey paper | Much less shine, a dried edge and a wet middle |
| The same hand and black spikes on all five cubicle doors | Off; one small dark scratch is left |
| Even tile walls | Three larger places where tiles fell off, beside the lantern and the towels (fewer triangles) |
| An empty bath bottom | Hair out of the drain, towards the steps |
| A black lump of cloth that says nothing | A hand reaches out from under it, and stays when the cloth is lifted |

## Chair room
| Seen | Now |
|---|---|
| The same bright squares around the doors | As above |
| Empty seats only | Two guests under dust sheets on the rows: at the back right, and beside the bare way on the left |
| The window is only a window | One chair hangs in front of it on ropes, a dark shape seen from the hall door |
| The clean chair tells nothing | A dark patch below it, a smear to the carpet, two cut loops of rope |
| The same white scratches on every ladder and spindle chair | Off (fewer triangles, times all those chairs) |
| Nine empty wall fields | Marks where portraits hung, round and square |
| A row of scratches every 0.95 m along all walls | In knots, with bare wall between |

## CHOICES
- Loot, hiding places, solids, ports, lamps and the crowd of chairs are not touched. The new things have no solid: the hanging one is over the bath out of reach from the rim, the hanging chair is 2.9 m above the floor, the guests sit within the row but their knees stick out 0.3 m.
- The hanging one throws the shadow of the skylight lamp that is there already.
- The doorways are shared, so this also changes the other rooms. `look-library` makes the plaster of one of the five ("Cramped") darker too: the blocks fit together, but that one then gets dark twice. Best leave that block of look-library out.

## WANTS
- `Assets/Shaders/Indoors.hlsl`, `Weep`: the white crust high on the walls (salt) is the lightest thing on the back walls of both rooms and looks like melted plastic. `0.4 * salt` to about `0.2 * salt`. Not done: it is for the whole castle.

## NOT proven
- Nothing ran in Unity. Pictures: own models, lamps and bounced light, drawn outside Unity without the patterns and without shine, 1.5 times lighter in the sheets. That the puddles are no longer pale is reckoned from the shader, not seen.
- Frame time not measured.

## Numbers
- Full detail before any simplifying, the whole room with doorways: bath house +5.2 thousand, chair room +5.1 thousand (0.6% each).
- Brightness the same: the average of the picture from the hall door is 7.6 -> 7.5 (bath) and 6.5 -> 6.5 (chairs).
- Compiles with all of `parts.txt`, and with `light-rooms` in between: 0 errors.
