# rooms-b: state (only the LIBRARY now; bath -> rooms-bath, dining -> rooms-dining)
DONE: everything of the library, look included (0 wrong in Check/Room, stairs 72 of 72, 0 errors with all parts). NEXT: only what the first pictures in Unity show.
The stairs were never the bug, LibraryGame was (see NEEDS.md).

## Hand-over for rooms-bath and rooms-dining (nothing of those rooms is written in code yet; pictures before: Pictures/Bath before.png, Dining before.png)
**Checker**: `Check/Room/` (copy of rooms-a/Check with the tables of Library, BathHouse and Dining hall in After.cs, made from the plan). Copy the folder, put your edited copies of game files in `Edited/`, `run.sh BathHouse count check "name:x,y,z:x,y,z"` makes FIXES.md from them, builds and checks. The parts of rooms-a and Stash of loot come first.
`Assets/Editor/Models/Joinery.cs` (rooms-b, shared): Board, Boards, Pull, Tray. It is owned here: tell rooms-b when you need a change, make other shared parts in your own folder.

### Bath, worked out on the real solids (idea, not checked)
- Real places differ from the table: boiler (-6.45, 4.35), basins x 1.3/2.75/4.2 on the south wall, cubicle i has its middle at x -3.45 + 1.3 i, toilets stand in i = 1, 3, 5.
- A cubicle to hide in has its door shut, so loot cannot lie there. Hide in i = 1, 3, 5 (OneIn 3, feet z 4.42, turn 180, leaf "Door"); toilets and loot (06 to 10) in i = 0, 2, 4: doors 0 and 4 open (about 95 and 84 degrees), door 2 gone, shoes to i = 2. The door needs a crack in the middle to look out (no slit at 1.5 m now). RoomPlan.Hide has no OneIn yet: ask rooms-a or add it.
- Bath: delete part "Water", its material and lamp-less spots stay. Out over the rim: two fallen blocks 0.5 and 1.0 m high on the south side (x 1.7 and 2.25, z -2.17), jump is 0.62.
- Gap for the Nerd: behind the boiler with BoilerZ 4.25, feet (-6.2, 0, 5.2). StoneBench instead of the bench at the east wall. Cupboard and ShowCase side by side on the slanted west wall (remove the towel rail), 0.09 from the wall because of the skirting.
- LowCabinet (19) with 18 on top at x -4.95 and a new basket with lid at x -3.95 on the south wall; mirror box (22) at x 0.3; Mat (30) at (0.1, 0, -4.2); Chest (24) on the east wall z -2.2 (remove the rail above it); pipes to hide 29 behind below the high shelf; WoodenBench (20) at the north wall x 5.2 (old basket and its 18,000 triangles away).
- The solid "High shelf" stands 2 cm above the board (y 1.62 against 1.6): lower it or 03 lies in it. "BathHouse tag" is of the old puzzle.
- RoomScenery.Bath puts touch boxes on the mirrors, "Basket", "Door 2" and "Door 6" (TornDoor) and water in the whole bath: those take the clicks of the new places, so they have to go.
### Dining, worked out (idea, not checked)
- There are NO solids for chairs, host chair, sideboard and armours. A dome is too small for M (radius 0.2): 03 to 06 need a larger cover (radius about 0.33, 0.5 high), hinge on the far rim.
- The table runs from z -8 to 10, so 08 at z -7.6. Under a chair only 0.41 m is free and a rung runs through the middle (Seat, y 0.13): without the rung 12 fits below the great chair; 13 and 14 fit under the table edge at x -1.0/1.0 before the chairs.
- 27/28 lie outside the walls in the plan: (-2.2 and 2.2, 0, 13.6). Back left corner for chest 29 at BackCorner(-1) u 1.6. No armour at z -12: 21 before the one at z -4.45, 22 at (8.2, 0, -7.8) between two niches.
- Cupboards fit at the left wall z -5.7 and the right wall z 7.75, curtain right z -10.7, buffet right z 0.4. Gap beside the sideboard: ShowCase(0) at z 2.97, feet (-8.2, 0, 2.36).
- Chairs: solids in the plan by name, one small Post<> (bits of who lies), fall backwards over the back foot, solid only again when nobody stands in it; 5 m noise. NightSetup has to call your setup after the bodies are there.
- Look: chandelier 90 with shadow off, tablecloth from red to stained linen (paint in TableCloth), fires redder, moon lower.
