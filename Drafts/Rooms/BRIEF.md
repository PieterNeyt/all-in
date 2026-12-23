# Brief for everybody who builds a part of the castle

Game: horror escape game in a crooked fairy-tale castle, two players (IT nerd, eye 1.76 m, thin; big one, eye 1.40 m, fits under tables), two NPCs (gym bro, tiny tourist), one polite and very wrong host (1.90 m). Funny in shape, truly scary in feeling. Read first: `Plan/PLAN.md` (the game), `Plan/KAMERS.md` (the rooms), both by the user and leading; the line "Wat niet klopt" is the one creepy detail of each room. Then `CLAUDE.md` and `Drafts/Hall/BRIEF.md` (kit and working rules; its last chapter "Newest direction" counts).

## Look
- Our own castle, continued inside: large worn stones, pointed arches, witch-hat slate, dark iron, dull gold, deep red. The huge clock and midnight are the theme. Withered with dust and cobwebs, yet just good enough to stay the night: a facade.
- Every room has its own main colour, light and sound, and a clear shape you recognise in the dark. A slightly odd shape, but still believable.
- It must feel really big, with rich content, but not crowded: ONE eye-catcher, two or three things to do, one creepy detail, and calm in between. No dead corners.
- Rooms are detailed (the user: "too low poly"): bevelled separate stones near eye level, mouldings, round things without corners. Objects may stay simple and chunky with flat colours, with enough well-chosen detail. No gore, no gambling, no losing of body parts. Not much visible wood, except where the room asks for it (viking hall). Patterns in `Paint.cs`: Masonry, Tiles, Wood, Cloth, Leather, Metal (calm). `Assets/Editor/Models/Hall.cs` is the example for stone, arches, windows; `HallFurniture.cs` and `HallDecay.cs` for things and cobwebs.
- Budget: room shell 250,000 triangles, all its things together 250,000. Use the same prefab many times rather than many models. Split meshes above 100,000 triangles into parts per area.

## Fitting together (never deviate)
- `Assets/Editor/Models/RoomPlan.cs` is the contract. Origin on the floor in the middle of the room, y up, floor at y 0 at every port. The wall leaves a rectangular hole 3.0 m wide and 3.8 m high at each port, through a wall 0.5 m thick; a port lies on the OUTER face. The frame, door and drag marks (`Doorway`, one shared prefab) are put there by the lead, not by you. Nothing of your room may pass that outer face at a port, and no other room part may stick out more than 0.5 m beyond `Size`.
- Every room on the ring has at least three ports: `Previous` and `Next` (to the neighbours on the ring) and `Hall`. Corridors have `Previous` and `Next`, and `Hall` where the shape allows it. Put them on different walls.
- Rooms move while the game runs. So: no baked light, no absolute places, nothing static outside the room. Light comes from `Lamps` in the plan, at most 10 per room of which at most 2 with shadow; a weak wide lamp without shadow may fill in for bounced light.
- Collisions: only boxes in `Solid`, a floor included. Keep ways free for 0.9 m wide.

## The logic of the moving castle
The castle is a clock. Twelve places lie in a ring around the great hall, one for each hour: I bedroom, II arched corridor, III library, IV shrinking corridor, V bath house, VI chair room, VII bent corridor, VIII clock room, IX portrait gallery, X bedroom of the NPCs, XI entrance corridor of the dining hall, XII dining hall. The ORDER never changes, so whoever follows the ring always comes past everything. But with every stroke of the clock (one game hour, 50 s) the ring turns one place, and the doors of the hall lead to other rooms. At midnight the dining hall stands below the great clock. Rooms only move when nobody looks at the door in between and nobody stands in it; you hear stone drag, feel it tremble, and see deep drag marks at every seam.

## Working rules
- Write only in the folder that your task names. Never edit `Assets`, never enter or leave Play Mode, never bake light, no git, no packages, delete nothing of others. The user has the editor open.
- Compile checks: `unity command --project-path . script run --file X.cs --dry-run < /dev/null` from the project folder; ten agents share that one editor, so use it sparingly.
- One editor class per room with `public static readonly RoomPlan Plan`, `public static GameObject Build()` (the shell) and `public static GameObject[] Things()` (its loose prefabs; names start with the room's name unless shared).
- Things that move in the game are separate parts with their joint in the right place.
- Look at your work with your own small viewer if you can, do not polish endlessly. Save early and in steps: the computer has crashed before. Report in at most 12 lines: what is there, spots, what you are not sure of.
