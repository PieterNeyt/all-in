# rooms-a: state

## For rooms-b (READY to use, compiled and checked outside Unity)
Files: `Assets/Editor/Models/Hideouts.cs`, `RoomPlaces.cs`, `Filth.cs`, `Assets/Scripts/Night/Grip.cs`, and `FIXES.md` (RoomPlan.cs, RoomMaker.cs). Compile with both: `check.sh loot rooms-a rooms-b` (Stash.IsDrawer comes from loot).

**Stashes, hiding places and furniture go into the plan of a room**, RoomMaker puts them in the prefab as `Spots/Stash 01` and `Spots/Hide 1`:
```
public static readonly RoomPlan Plan = new RoomPlan
{
    ...,
    Loots = new[]
    {
        new RoomPlan.Loot(2, StashKind.Open, Size.Medium, V(-1.5f, 0f, -9.2f), 90f),                    // number, kind, largest, place of its underside, turn
        new RoomPlan.Loot(1, StashKind.Below, Size.Small, V(...)).Below("Runner corner", V(-150f, 0f, 0f)),  // with a lid: part name, open turn, open shift, metres heard
        new RoomPlan.Loot(5, StashKind.Inside, Size.Small, V(...)).InDrawer("Drawer", 0.3f, 2f),         // loot comes along
    },
    Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(...), 90f) },                                   // feet, and the way he looks out
}.With(Hideouts.Cupboard(V(-1.96f, 0f, -7f), 90f), Hideouts.Chest(10, V(...), 90f));                   // furniture brings its model, solids, loot and hiding place
```
- `Size` inside a class that has its own `Size` is `global::Size`.
- A lid is the part of that name nearest to the place (at most 1.6 m), in the shell or in a thing. It gets a box collider and a `Grip`, which passes the click on: the lid does NOT have to be a child of the Stash.
- Call `Hideouts.All()` once in the list of shared models (see NEEDS); every room only places them.

**Pieces** (origin: floor, middle of the back; +z is the front; number = loot place, 0 = none):
| Call | wide x deep x high | holds |
|---|---|---|
| `Cupboard(at, turn)` | 0.98 x 0.8 x 2.2 | HidePlace Cupboard, slit at 1.0 to 1.9 m, leaf turns out 0.9 |
| `Curtain(at, turn)` | 1.2 x 0.8 x 2.35 | HidePlace Cupboard behind cloth |
| `StoneBench(at, turn)` | 1.4 x 0.5 x 0.5 | HidePlace Low |
| `Chest(n, ...)` | 0.78 x 0.56 x 0.66 | in, M |
| `Box(n, ...)` | 0.38 x 0.26 x 0.17, no solid | in, K |
| `Console(drawer, top, ...)` | 0.96 x 0.44 x 0.9 | in K, open M |
| `LowCabinet(n, ...)` | 0.82 x 0.52 x 0.72 | in, M, flap falls forward |
| `ShowCase(n, ...)` | 0.74 x 0.52 x 2.05 | in, M, at 1.0 m |
| `WoodenBench(n, ...)` | 1.04 x 0.42 x 0.56 | below, M |
| `SideTable(top, below, ...)` | 0.64 x 0.46 x 0.76 | open M, below M |
| `Column(n, ...)` origin = middle | 0.72 round, 0.86 high | open, M |
| `Shelf(n, ...)` origin = wall, on the board | 0.5 x 0.18 | open, K |
| `Bin(n, ...)` | 0.7 x 0.52 x 0.52 | in, M, open at the top |
| `Mat(n, at, turn, model)` origin = the edge it folds over | 0.9 x 0.6 | below, K; `MatModel(name, paint)` for one in your own colour |
| `FallenChair(n, ...)` origin = wall | 0.8 x 1.05 x 1.2 | below, M |
| `LeaningPainting(n, ...)` | 1.1 x 0.66 x 1.1 | behind, M |
| `RolledCarpet(n, ...)` | 1.3 x 0.85 | behind, M |
| `Plinth(n, ...)` origin = middle | 0.74 square, 0.3 high | open, G |
| `Pew(below, top, isHide, ...)` two joined seats | 1.3 x 0.5, seat 0.56, back 1.05 | below M, open M, or HidePlace Low |
| `LooseChair(n, ...)` origin = middle, no solid; its model is in the chairs draft | a chair | below, K, tips over with one click (5 m) |
| `Coat(n, ...)` origin = wall | 0.7 x 0.2 | in, K |
| `Hatch(n, ...)` origin = middle, no solid | 0.56 square, 0.13 high | in, K |
| `Ledge(n, ...)` origin = wall, on top of the stone | 1.04 x 0.42 | open, M |

`Pew, LooseChair, Coat, Hatch, Ledge` compile and stand in the chairs draft only: check them in your own room.
`Hideouts.HollowWall(name, face, u0, u1, high, (hole, deep)...)`: solids of a wall with holes one can reach into.
`Louds = new[] { new RoomPlan.Loud(middle, size, 4f) }` in a plan: a floor heard 4 m away, also below somebody who crouches (LoudFloor).

**Dirt**: `Filth.Nails / Hand / Drips / Stain / Cobweb` on a WallFace, and `Filth.Over(model, ...)` with `Dull`, `Mouldy`, `Sooty` to darken a whole model just before Save.

**Checking**: `Check/run.sh after <ClassName> count check "name:x,y,z:x,y,z"` makes the room outside Unity, tests all 30 places (kind, size, every item, sight from 1.25/1.4/1.76, walking) and draws `Check/Pictures/above-*.png`. Copy `Check/` to use it for your rooms and add your tables in After.cs.

## For rooms-chairs
A started Chair room is in `Check/chairs-draft.js` (edits on the frozen ChairRoom.cs; writes `Check/chairs-draft.cs`, the whole edited file). It has all 30 places and 6 hiding places, darker lamps, dirt and scratches. NOT finished: the checker found 20 faults, in places 05, 06, 07, 12, 19, 23, 25 and hide 6 (curtain). Copy `Check/`, put the file in `Edited/ChairRoom.cs`, run `run.sh after Chairs check` (its table is in After.cs). Nobody has looked at its pictures.
Not started: tipping of the other chairs (needs a Post, 5 m) and bumping a chair (6 m). The night scene has no ChairCrowd: every chair is a Thing, its solid is the box "Chair" in Solid, one for each place.

## Mine
Arched corridor and Portrait gallery: done, see NEEDS.md. FIXES.md is made by `Check/edit1.js, edit2.js, edit3.js` and then `Check/blocks.js`, from `Check/Edited`: change those, not FIXES.md.
