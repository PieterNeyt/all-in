# rooms-a: needs
Ready to build in: Arched corridor, Portrait gallery, shared pieces, plan extension. The Chair room is with rooms-chairs.

## Order
1. Copy `Assets` together with net, night, castle, loot (Stash.IsDrawer) and hunter, then `FIXES.md` (50 blocks on RoomPlan, RoomMaker, Corridors, Stonework, PortraitGallery, RoomScenery). rooms-b and rooms-chairs need both.
2. In Unity: `Hideouts.All()` once, then `RoomMaker.Make("Arched corridor", true)` and `RoomMaker.Make("Portrait gallery", true)`, then `NightSetup.Build()`.
3. Nothing to connect: places, lids, hiding places and loud floors are in the room prefab, under `Spots`.

## What is in
| Room | Places | Hiding places |
|---|---|---|
| Arched corridor | 30 | 2 Cupboard, 1 Gap, 1 Low |
| Portrait gallery | 30 | 2 Cupboard (one is a curtain), 1 Gap, 2 Low |
- Heard 4 m, also when you crouch: the wet end of the runner in the corridor, and the planks beside the runner in the gallery (`LoudFloor`). Walking upright is already heard 4 m everywhere (hunter).
- Darker lamps, matte dirty colours, mould, soot, drips, nails, hands, cobwebs.

## Changes others notice
- Stonework: the lifted corner of a runner opens the other way and has room below it. Every room that uses `Stonework.Runner` gets this when it is made again.
- Corridor: the recess of "Dead stairs" is a dark hole now, and the drain has a kerb a hand high.
- Gallery: planks instead of stone, benches 0.17 m higher (the cushion touch in RoomScenery moved along), some portraits are lids.
- The puzzles of the old castle in these two rooms were not run with the new furniture.

## CHOICES
- Coordinates of the plan are moved to a real surface that all four can see and reach. Numbers, kinds and sizes are those of the plan. See `Check/Pictures/above-*.png`.
- Gallery place 6 lies behind the cloth of the easel: cover, not a hiding place.
- A loud floor speaks once every 1.2 m walked.

## WANTS
- hunter: a lying pose for HideKind.Low that fits below a bench 1.4 m wide with 0.4 m free.
- sound: the planks have no creak of their own, only the ordinary wooden step. "Creak 2" fits.

## Checked outside Unity (`Check/run.sh`)
- Both rooms: 30 places, 0 wrong: kind and size, on a surface, every item that may lie there goes through no wall or furniture, seen within reach from eyes at 1.25, 1.4 and 1.76 m, lids clickable.
- Every hiding place has room for a body and can be walked to, and so can all three doors of both rooms. castle's Walk makes his ground in both rooms and finds the way between all doors.
- `check.sh castle net night loot rooms-a rooms-b demon gerald hunter`, with the real Unity libraries: 0 errors.
- Triangles: corridor 338,695 (was 343,632), gallery 838,881 (was 826,947).

## NOT proven
- Nothing ran in Unity: no prefab made, no lid opened, no frame rate measured. The pictures come from my own drawing tool, with a brightness meant to resemble the game.
- LoudFloor only compiles.
- The leaf of the bottom door can swing over the mats of corridor 29 and gallery 30.
- The portraits themselves are still rather colourful.

## techniques.md
Used: 1 (few triangles), 3 and 4 (colour in the corners, no textures), 5 (small warm lamps), 7 (box solids only), 11 (click the lid itself), 13 (dark between islands of light). Left out: 8 (no new sounds), and 2, 6, 9, 10, 12 and 14 to 16, which are not about this part.
