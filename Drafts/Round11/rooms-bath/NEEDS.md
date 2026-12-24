# rooms-bath: needs
`Assets/Rooms/BathHouse.prefab` is of 11:41, older than the code, without any stash: make it again (step 2).
At 11:50 the code of this folder was already in `Assets/` (compared: BathPlaces.cs the same, BathHouse.cs the same but for empty lines, RoomScenery.Bath the same). Do NOT apply FIXES.md again there: it is written against `Base` and will miss.

1. Order in a fresh copy: loot, rooms-a, then `rooms-bath/Assets` and `node AgentScripts/fixes.js Drafts/Round11/rooms-bath/FIXES.md really` (BathHouse.cs, RoomScenery.cs).
2. In Unity: `Hideouts.All()` once, `RoomMaker.Make("BathHouse", true)`, then `NightSetup.Build()`. A prefab that is older than BathHouse.cs has to be made again.
3. Nothing to place or connect: 30 places, 6 hiding places and 4 loud puddles are in the plan. `RoomScenery.Bath` adds the splash of the puddles and gives the three cubicles `OneIn = 3`; it has to run before the hunter collects the hiding places.
4. Leave out the block of `Round10/triangles` for `BathHouse.cs`, `Plate` (`float edge = ...`): it is already in here.
5. For techniques.md. Used: matte everywhere and only puddles smooth, dirt in the vertex colours (no textures, no decals), coarser cells for china and shoes, no thin sides on tiles that do not stick out. Left out: reflections in the puddles (cost), decals (every one is a draw), steam (nothing in the plan).

## CHOICES
- The plan has coordinates that lie inside walls or furniture; every place kept its number, kind and size, but moved to the nearest spot where it fits.
- Hidden under the bath bench is hidden under a STONE bench at the east wall (the shared piece from rooms-a), not under a wooden one at the south wall. The wooden bench, with loot 20 below it, stands at the north wall beside the cubicles.
- The third cubicle has no door and holds the shoes and a toilet; the first and fifth stand open. The second, fourth and sixth are shut: those are the hiding places.
- Two fallen blocks of 0.5 m in the bath are the way to climb out besides the stairs.
- Water, blockage, basket, bench, tag, herbs and the knocking door are gone. The OLD scene (`RoomPuzzleSetup.Bath`, `SmallRoomsSetup`, `LateCatch` with its torn door) asks for some of them: it still compiles, but `CastleSetup` will fail on this room when somebody builds it again.
- Lamps: one with shadow (skylight), lantern and fire without. Three lamps less than before.

## NOT proven
- Nothing of this was seen in Unity by me: no Play Mode, no real light, no frame time.
- Climbing the blocks and hearing the puddles were only reasoned from the code.
- 319,000 triangles; 83,000 are the shared doorways, 140,000 the shell.
