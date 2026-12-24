# rooms-chairs: to put it in
Order: castle net night loot rooms-a (and the rest), this one last. `check.sh castle net night loot rooms-a demon gerald hunter rooms-chairs` gives 0 errors.
1. Copy `Assets/` over the project, then `node AgentScripts/fixes.js Drafts/Round11/rooms-chairs/FIXES.md really` (ChairRoom.cs, ChairCrowd.cs, NightSetup.cs).
2. In the editor: `Hideouts.All()` (if not yet done), `ChairSound.Make()` (Hotel/Parts/Chair sounds), then `RoomMaker.Make("Chair room", true)`.
3. `NightSetup.Build()`. It calls `ChairSetup.Add(rooms[6], 6)`: that gives the room its crowd (one draw for every kind of chair), and to every loose chair the click. Nothing else to connect.
Room and scene belong together: after every `RoomMaker.Make("Chair room", ...)` build the scene again, or ChairSetup throws.

# CHOICES
- 128 chairs instead of "more than 200": bare ways along both side walls, before the hall wall and below the window, or nobody (nor he) reaches the walls. 85 of them can be tipped; five stacks, the kept chairs and the rows of theatre seats cannot.
- All 30 places keep the number, kind and size of the table; most stand somewhere else than its coordinates. No hatch in the floor and no coat stand: 26 is a box on a console, 28 its drawer. 20 is a show case, 25 a table below the window (the sill is at 2.5 m).
- 01, 08, 09, 10, 19 lie below a loose chair: tip it. A chair falls away from the nearest way and leans on the next one, so it never blocks a way. It stays down until the next night; nobody can put it up again.
- Tipped is heard 5 m, walked into 6 m. Creeping does not bump; stacks do not count.
- The chairs turn to the player of that computer, so not the same on every computer. They look at the door you look through while you are outside.
- No cords: the plan says they may stay, not that they must.
- The bare lamp shines down in a cone of 150 degrees and the other one in 24: one shadow picture each instead of six. The five old cobwebs (85,000 triangles) are replaced by small ones.

# WANTS
Nothing.

# NOT PROVEN
- Nothing ran in Unity: not the room, the scene, tipping, bumping, the sounds (never heard), the frame rate or two computers. The code of LooseChairs only compiles; it was not simulated.
- `RenderParams.rendererShaderUserValue` (chairs cut off at the doorway) exists in this Unity and compiles, but was not seen at work with instancing.
- Light and darkness come from the drawing outside Unity, not from the game.
- Loot that a player lays on a loose chair stays hanging in the air when that chair is tipped.
